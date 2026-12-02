import L from 'leaflet';
import type { BlockRow, GeoJsonPolygon, Plant } from '../api/types';

export type LatLng = [number, number]; // [lat, lng], Leaflet order

const round6 = (n: number) => Math.round(n * 1e6) / 1e6;

/** GeoJSON ring ([lng, lat]) -> Leaflet positions ([lat, lng]), without the closing duplicate. */
export function polygonToLatLngs(polygon: GeoJsonPolygon | null | undefined): LatLng[] {
  const ring = polygon?.coordinates?.[0] ?? [];
  const points = ring.map(([lng, lat]) => [lat, lng] as LatLng);
  if (points.length > 1) {
    const [a, b] = [points[0], points[points.length - 1]];
    if (a[0] === b[0] && a[1] === b[1]) points.pop();
  }
  return points;
}

/** Leaflet positions -> closed GeoJSON polygon, rounded to the database's 6 decimal places. */
export function latLngsToPolygon(points: LatLng[]): GeoJsonPolygon {
  const ring = points.map(([lat, lng]) => [round6(L.Util.wrapNum(lng, [-180, 180], true)), round6(lat)]);
  ring.push([...ring[0]]);
  return { type: 'Polygon', coordinates: [ring] };
}

/** Area-weighted centre of a polygon (falls back to the average for slivers). Used as the farm/block pin. */
export function centroid(points: LatLng[]): LatLng {
  let area = 0;
  let cx = 0;
  let cy = 0;
  for (let i = 0; i < points.length; i++) {
    const [y1, x1] = points[i];
    const [y2, x2] = points[(i + 1) % points.length];
    const cross = x1 * y2 - x2 * y1;
    area += cross;
    cx += (x1 + x2) * cross;
    cy += (y1 + y2) * cross;
  }
  if (Math.abs(area) < 1e-12) {
    const avg = points.reduce(([a, b], [y, x]) => [a + y, b + x], [0, 0]);
    return [round6(avg[0] / points.length), round6(avg[1] / points.length)];
  }
  return [round6(cy / (3 * area)), round6(cx / (3 * area))];
}

/** Ray-casting point-in-polygon test (fine at farm scale). */
export function contains(points: LatLng[], [lat, lng]: LatLng): boolean {
  let inside = false;
  for (let i = 0, j = points.length - 1; i < points.length; j = i++) {
    const [yi, xi] = points[i];
    const [yj, xj] = points[j];
    if (yi > lat !== yj > lat && lng < ((xj - xi) * (lat - yi)) / (yj - yi) + xi) inside = !inside;
  }
  return inside;
}

/** Metres between two points. */
export function distanceM(a: LatLng, b: LatLng): number {
  return L.latLng(a).distanceTo(L.latLng(b));
}

/** Area in m² (spherical approximation, plenty for a farm). */
export function areaM2(points: LatLng[]): number {
  const R = 6378137;
  const rad = (d: number) => (d * Math.PI) / 180;
  let total = 0;
  for (let i = 0; i < points.length; i++) {
    const [lat1, lng1] = points[i];
    const [lat2, lng2] = points[(i + 1) % points.length];
    total += rad(lng2 - lng1) * (2 + Math.sin(rad(lat1)) + Math.sin(rad(lat2)));
  }
  return Math.abs((total * R * R) / 2);
}

/** Drops jitter from a freehand stroke (Douglas-Peucker, ~1.5 screen pixels). */
export function simplifyStroke(map: L.Map, points: L.LatLng[]): LatLng[] {
  if (points.length < 3) return points.map((p) => [p.lat, p.lng]);
  const projected = points.map((p) => map.latLngToLayerPoint(p));
  return L.LineUtil.simplify(projected, 1.5).map((pt) => {
    const ll = map.layerPointToLatLng(pt);
    return [ll.lat, ll.lng] as LatLng;
  });
}

export function rowLine(row: BlockRow): [LatLng, LatLng] | null {
  if (row.startLatitude === null || row.startLongitude === null || row.endLatitude === null || row.endLongitude === null) return null;
  return [
    [row.startLatitude, row.startLongitude],
    [row.endLatitude, row.endLongitude],
  ];
}

export interface RowPost {
  post: number;
  at: LatLng;
  plants: Plant[];
}

/**
 * Every post along a drawn row, numbered from the start (post 1). With post spacing, posts are spaced exactly
 * and their count comes from the row length; without it, the row is split evenly up to the highest planted post.
 */
export function rowPosts(row: BlockRow, plants: Plant[]): RowPost[] {
  const line = rowLine(row);
  if (!line) return [];
  const inRow = plants.filter((p) => p.rowId === row.rowId && p.positionInRow !== null);
  // The real (entered) length decides how many posts fit; the hand-drawn line only says where they go.
  const realLength = row.lengthM ?? distanceM(line[0], line[1]);
  const spacing = row.postSpacingM && row.postSpacingM > 0 && realLength > 0 ? row.postSpacingM : null;
  const highestPlanted = inRow.reduce((m, p) => Math.max(m, p.positionInRow!), 0);
  const fitted = spacing ? Math.floor(realLength / spacing + 1e-6) + 1 : highestPlanted;
  const count = Math.min(Math.max(fitted, highestPlanted), 2000);
  const step = fitted > 1 ? 1 / (fitted - 1) : 0;

  const posts: RowPost[] = [];
  for (let n = 1; n <= count; n++) {
    // Spread evenly from post 1 to the last post that fits; planted posts beyond it carry on along the line.
    const t = (n - 1) * step;
    posts.push({
      post: n,
      at: [line[0][0] + (line[1][0] - line[0][0]) * t, line[0][1] + (line[1][1] - line[0][1]) * t],
      plants: inRow.filter((p) => p.positionInRow === n),
    });
  }
  return posts;
}

/** Spacing that fits `count` posts from end to end of a row of `lengthM`. */
export const spacingForCount = (lengthM: number, count: number) => Math.round((lengthM / Math.max(1, count - 1)) * 100) / 100;

/** Length of a row: the entered length, else the drawn line. */
export function rowLength(row: BlockRow): number | null {
  if (row.lengthM !== null) return row.lengthM;
  const line = rowLine(row);
  return line ? distanceM(line[0], line[1]) : null;
}

export const formatArea = (m2: number) => (m2 >= 10_000 ? `${(m2 / 10_000).toFixed(2)} ha` : `${Math.round(m2)} m²`);
