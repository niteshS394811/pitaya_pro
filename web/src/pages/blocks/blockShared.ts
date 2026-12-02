import type { BlockRow, Plant } from '../../api/types';
import { joinParts } from '../../lib/format';

export interface BlockTabProps {
  farmId: number;
  blockId: number;
  rows: BlockRow[];
  rowsUnavailable: boolean;
  reloadRows: () => Promise<void>;
}

/** "Row 1 · Post 3", falling back to the plant id. */
export function plantLabel(plant: Plant, rows: BlockRow[]): string {
  const row = rows.find((r) => r.rowId === plant.rowId);
  const parts = [row?.rowLabel, plant.positionInRow !== null && `Post ${plant.positionInRow}`];
  return joinParts(parts, ' · ') || `Plant #${plant.plantId}`;
}
