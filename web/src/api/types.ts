// Shapes match docs/api/*.md and openapi.json.

export interface LoginResponse {
  accessToken: string;
  accessTokenExpiresAtUtc: string;
  refreshToken: string;
  refreshTokenExpiresAtUtc: string;
}

/** Outline drawn on the map: one closed ring of [longitude, latitude]. */
export interface GeoJsonPolygon {
  type: 'Polygon';
  coordinates: number[][][];
}

export interface Farm {
  farmId: number;
  farmName: string;
  address: string | null;
  latitude: number | null;
  longitude: number | null;
  region: string | null;
  climateZone: string | null;
  createdAt: string;
  boundary: GeoJsonPolygon | null;
}
export type FarmInput = Omit<Farm, 'farmId' | 'createdAt'>;

export interface FarmBlock {
  blockId: number;
  farmId: number;
  blockName: string;
  area: number | null;
  latitude: number | null;
  longitude: number | null;
  growingSystem: string | null;
  trellisSystem: string | null;
  irrigationSystem: string | null;
  soilType: string | null;
  mulchingType: string | null;
  notes: string | null;
  boundary: GeoJsonPolygon | null;
}
export type FarmBlockInput = Omit<FarmBlock, 'blockId' | 'farmId'>;

export interface Plant {
  plantId: number;
  blockId: number;
  varietyId: number | null;
  plantingDate: string | null;
  status: string;
  notes: string | null;
  rowId: number | null;
  positionInRow: number | null;
  source: string | null;
}
export type PlantInput = Omit<Plant, 'plantId' | 'blockId' | 'status'> & { status: string | null };

/** Sent and received as numbers; order matters (see PlantObservation.cs). */
export const STAGES = ['Bud', 'Flower', 'Fruit', 'Harvested', 'None'] as const;
export const GROWTH_LEVELS = ['Min', 'Normal', 'Excessive'] as const;

export interface PlantObservation {
  observationId: number;
  blockId: number;
  varietyId: number | null;
  plantId: number | null;
  observationDate: string;
  stage: number | null;
  growth: number | null;
  budCount: number | null;
  flowerCount: number | null;
  fruitCount: number | null;
  notes: string | null;
  createdAt: string;
}
export type PlantObservationInput = Omit<PlantObservation, 'observationId' | 'blockId' | 'createdAt'>;

export const SUPPORT_TYPES = ['SinglePost', 'Trellis'] as const;
export type SupportType = (typeof SUPPORT_TYPES)[number];

export interface BlockRow {
  rowId: number;
  blockId: number;
  rowLabel: string;
  sortOrder: number;
  supportType: SupportType;
  orientationDegrees: number | null;
  lengthM: number | null;
  postSpacingM: number | null;
  rowSpacingM: number | null;
  notes: string | null;
  startLatitude: number | null;
  startLongitude: number | null;
  endLatitude: number | null;
  endLongitude: number | null;
}
export type BlockRowInput = Omit<BlockRow, 'rowId' | 'blockId'>;

export const SEVERITIES = ['Present', 'Concern', 'Infestation'] as const;
export type Severity = (typeof SEVERITIES)[number];
export const KNOWN_PESTS = ['Stink bug', 'Mango flower beetle', 'Sugar cane grub', 'Birds and bats', 'Cochineal'];

export interface PestObservation {
  pestObservationId: number;
  blockId: number;
  rowId: number | null;
  plantId: number | null;
  observationDate: string;
  pestName: string;
  severity: Severity;
  treatment: string | null;
  treatmentDate: string | null;
  notes: string | null;
  createdAt: string;
}
export type PestObservationInput = Omit<PestObservation, 'pestObservationId' | 'blockId' | 'createdAt'>;

export const TEST_TYPES = ['SOIL', 'LEAF'] as const;
export type TestType = (typeof TEST_TYPES)[number];

export interface TestResult {
  resultId: number;
  analyteCode: string;
  value: number;
  unit: string;
  rangeMin: number | null;
  rangeMax: number | null;
  status: 'Low' | 'OK' | 'High' | null;
}

export interface TestRecord {
  testId: number;
  farmId: number;
  blockId: number | null;
  rowId: number | null;
  varietyId: number | null;
  plantId: number | null;
  testType: TestType;
  sampleLabel: string | null;
  plantPart: string | null;
  labName: string | null;
  labFileNo: string | null;
  analysisPackage: string | null;
  sampleDate: string | null;
  dateReceived: string | null;
  resultDate: string | null;
  cropStage: string | null;
  latitude: number | null;
  longitude: number | null;
  reportUrl: string | null;
  notes: string | null;
  results: TestResult[];
}

export interface TestRecordInput {
  testType: TestType;
  blockId: number | null;
  rowId: number | null;
  sampleLabel: string | null;
  plantPart: string | null;
  labName: string | null;
  labFileNo: string | null;
  sampleDate: string | null;
  resultDate: string | null;
  cropStage: string | null;
  notes: string | null;
  results: { analyteCode: string; value: number; unit: string; rangeMin: number | null; rangeMax: number | null }[];
}
