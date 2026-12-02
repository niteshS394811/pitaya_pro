import L from 'leaflet';
import 'leaflet/dist/leaflet.css';
import { useEffect, useMemo, useRef, useState } from 'react';
import { LayersControl, MapContainer, Marker, Polygon, Polyline, TileLayer, useMap, useMapEvents } from 'react-leaflet';
import { simplifyStroke, type LatLng } from '../lib/geo';

// Australia, where the client's farm is, for an empty map.
export const DEFAULT_CENTER: LatLng = [-25.3, 133.8];
export const DEFAULT_ZOOM = 4;

export interface MapPoint {
  id: string;
  lat: number;
  lng: number;
  label: string;
  kind?: 'farm' | 'block';
}

/** A CSS pin instead of Leaflet's default PNG marker (which breaks under bundlers). */
export const pin = (kind: 'farm' | 'block' | 'pick') =>
  L.divIcon({
    className: '',
    html: `<span class="map-pin map-pin-${kind}"></span>`,
    iconSize: [28, 28],
    iconAnchor: [14, 28],
    popupAnchor: [0, -26],
  });

/** Street map plus satellite (useful for tracing rows and outlines from the ground). */
export function BaseLayers({ satellite = false }: { satellite?: boolean }) {
  return (
    <LayersControl position="topright">
      <LayersControl.BaseLayer checked={!satellite} name="Map">
        <TileLayer attribution='&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors' url="https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png" maxZoom={21} maxNativeZoom={19} />
      </LayersControl.BaseLayer>
      <LayersControl.BaseLayer checked={satellite} name="Satellite">
        <TileLayer
          attribution="Tiles &copy; Esri, Maxar, Earthstar Geographics"
          url="https://server.arcgisonline.com/ArcGIS/rest/services/World_Imagery/MapServer/tile/{z}/{y}/{x}"
          maxZoom={21}
          maxNativeZoom={18}
        />
      </LayersControl.BaseLayer>
    </LayersControl>
  );
}

/** Zooms to the given points whenever `fitKey` changes (not on every re-render, so drawing doesn't jump). */
export function FitTo({ points, fitKey, maxZoom = 18 }: { points: LatLng[]; fitKey: string; maxZoom?: number }) {
  const map = useMap();
  useEffect(() => {
    if (!points.length) return;
    if (points.length === 1) map.setView(points[0], Math.min(maxZoom, 16));
    else map.fitBounds(L.latLngBounds(points), { padding: [40, 40], maxZoom });
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [fitKey, map]);
  return null;
}

export type DrawMode = 'polygon' | 'line' | null;

/**
 * Freehand drawing with mouse, pen or finger. In 'polygon' mode the stroke is traced and closed into an outline;
 * in 'line' mode you drag from one end of the row to the other. Map panning is paused while drawing.
 */
export function DrawLayer({ mode, onComplete, color = '#1976d2' }: { mode: DrawMode; onComplete: (points: LatLng[]) => void; color?: string }) {
  const map = useMap();
  const [stroke, setStroke] = useState<LatLng[]>([]);
  const done = useRef(onComplete);
  done.current = onComplete;

  useEffect(() => {
    if (!mode) return;
    const el = map.getContainer();
    map.dragging.disable();
    map.doubleClickZoom.disable();
    map.boxZoom.disable();
    el.classList.add('map-drawing');

    let drawing = false;
    let points: L.LatLng[] = [];
    const toLatLng = (e: PointerEvent) => map.mouseEventToLatLng(e as unknown as MouseEvent);
    const show = () => setStroke(points.map((p) => [p.lat, p.lng]));

    const down = (e: PointerEvent) => {
      if (e.pointerType === 'mouse' && e.button !== 0) return;
      if ((e.target as HTMLElement).closest('.leaflet-control')) return;
      e.preventDefault();
      e.stopPropagation();
      drawing = true;
      el.setPointerCapture(e.pointerId);
      points = [toLatLng(e)];
      show();
    };
    const move = (e: PointerEvent) => {
      if (!drawing) return;
      e.preventDefault();
      const next = toLatLng(e);
      if (mode === 'line') {
        points = [points[0], next];
      } else {
        const last = map.latLngToContainerPoint(points[points.length - 1]);
        if (last.distanceTo(map.latLngToContainerPoint(next)) < 3) return;
        points.push(next);
      }
      show();
    };
    const up = (e: PointerEvent) => {
      if (!drawing) return;
      drawing = false;
      if (el.hasPointerCapture(e.pointerId)) el.releasePointerCapture(e.pointerId);
      setStroke([]);
      if (mode === 'line') {
        if (points.length === 2 && map.latLngToContainerPoint(points[0]).distanceTo(map.latLngToContainerPoint(points[1])) > 12) {
          done.current(points.map((p) => [p.lat, p.lng]));
        }
      } else {
        const simplified = simplifyStroke(map, points);
        if (simplified.length >= 3) done.current(simplified);
      }
    };

    // Capture phase, so Leaflet's own handlers never see the stroke.
    el.addEventListener('pointerdown', down, true);
    el.addEventListener('pointermove', move, true);
    el.addEventListener('pointerup', up, true);
    el.addEventListener('pointercancel', up, true);
    return () => {
      el.removeEventListener('pointerdown', down, true);
      el.removeEventListener('pointermove', move, true);
      el.removeEventListener('pointerup', up, true);
      el.removeEventListener('pointercancel', up, true);
      el.classList.remove('map-drawing');
      map.dragging.enable();
      map.doubleClickZoom.enable();
      map.boxZoom.enable();
      setStroke([]);
    };
  }, [map, mode]);

  if (stroke.length < 2) return null;
  return mode === 'polygon' ? (
    <Polygon positions={stroke} pathOptions={{ color, weight: 3, dashArray: '6 6', fillOpacity: 0.12 }} interactive={false} />
  ) : (
    <Polyline positions={stroke} pathOptions={{ color, weight: 5, dashArray: '8 6' }} interactive={false} />
  );
}

function ClickToPick({ onPick }: { onPick: (lat: number, lng: number) => void }) {
  useMapEvents({ click: (e) => onPick(e.latlng.lat, e.latlng.lng) });
  return null;
}

/** Click (or drag the pin) to set a location. Coordinates are rounded to 6 places, the database precision. */
export function LocationPicker({
  lat,
  lng,
  onPick,
  context = [],
}: {
  lat: number | null;
  lng: number | null;
  onPick: (lat: number, lng: number) => void;
  /** Other points to show for reference (e.g. the farm when placing a block). */
  context?: MapPoint[];
}) {
  const round = (n: number) => Math.round(n * 1e6) / 1e6;
  const pick = (a: number, b: number) => onPick(round(a), round(L.Util.wrapNum(b, [-180, 180], true)));
  const has = lat !== null && lng !== null && !Number.isNaN(lat) && !Number.isNaN(lng) && Math.abs(lat) <= 90 && Math.abs(lng) <= 180;
  const startPoints = useMemo<LatLng[]>(() => (has ? [[lat!, lng!]] : context.map((p) => [p.lat, p.lng])), [has, lat, lng, context]);

  return (
    <div className="map-shell picker" style={{ height: 280 }}>
      <MapContainer center={DEFAULT_CENTER} zoom={DEFAULT_ZOOM} scrollWheelZoom className="map">
        <BaseLayers />
        <FitTo points={startPoints} fitKey={startPoints.length ? 'ready' : 'empty'} />
        <ClickToPick onPick={pick} />
        {context.map((p) => (
          <Marker key={p.id} position={[p.lat, p.lng]} icon={pin(p.kind ?? 'farm')} title={p.label} />
        ))}
        {has && (
          <Marker
            position={[lat!, lng!]}
            icon={pin('pick')}
            draggable
            eventHandlers={{ dragend: (e) => pick((e.target as L.Marker).getLatLng().lat, (e.target as L.Marker).getLatLng().lng) }}
          />
        )}
      </MapContainer>
      <div className="map-hint">{has ? 'Drag the pin or click to move it' : 'Click the map to set the location'}</div>
    </div>
  );
}
