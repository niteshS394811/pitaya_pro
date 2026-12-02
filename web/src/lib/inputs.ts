import type { BlockRow, BlockRowInput, Farm, FarmBlock, FarmBlockInput, FarmInput } from '../api/types';

// PUT replaces every field, so map edits start from the full saved record and change only what was drawn.

export const farmInput = (f: Farm): FarmInput => ({
  farmName: f.farmName,
  address: f.address,
  latitude: f.latitude,
  longitude: f.longitude,
  region: f.region,
  climateZone: f.climateZone,
  boundary: f.boundary,
});

export const blockInput = (b: FarmBlock): FarmBlockInput => ({
  blockName: b.blockName,
  area: b.area,
  latitude: b.latitude,
  longitude: b.longitude,
  growingSystem: b.growingSystem,
  trellisSystem: b.trellisSystem,
  irrigationSystem: b.irrigationSystem,
  soilType: b.soilType,
  mulchingType: b.mulchingType,
  notes: b.notes,
  boundary: b.boundary,
});

export const rowInput = (r: BlockRow): BlockRowInput => ({
  rowLabel: r.rowLabel,
  sortOrder: r.sortOrder,
  supportType: r.supportType,
  orientationDegrees: r.orientationDegrees,
  lengthM: r.lengthM,
  postSpacingM: r.postSpacingM,
  rowSpacingM: r.rowSpacingM,
  notes: r.notes,
  startLatitude: r.startLatitude,
  startLongitude: r.startLongitude,
  endLatitude: r.endLatitude,
  endLongitude: r.endLongitude,
});
