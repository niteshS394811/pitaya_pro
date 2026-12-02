import { Pencil, Plus, Rows3, Sprout, Trash2 } from 'lucide-react';
import { useState, type FormEvent } from 'react';
import { useSearchParams } from 'react-router-dom';
import { ApiError } from '../../api/client';
import { rowsApi } from '../../api/endpoints';
import { SUPPORT_TYPES, type BlockRow, type SupportType } from '../../api/types';
import { Badge, Button, Card, ChipGroup, DetailList, EmptyState, ErrorBanner, ErrorState, IconButton, Modal, TextArea, TextField, useFeedback } from '../../components/ui';
import { supportTypeLabel } from '../../lib/format';
import { useForm } from '../../lib/useForm';
import { numberOrNull, str, textOrNull, v } from '../../lib/validators';
import { distanceM, rowLength, spacingForCount } from '../../lib/geo';
import type { BlockTabProps } from './blockShared';

export function RowsTab({ farmId, blockId, rows, reloadRows, rowsError }: BlockTabProps & { rowsError?: string }) {
  const [, setSearch] = useSearchParams();
  const { confirm, toast } = useFeedback();
  const [editing, setEditing] = useState<BlockRow | 'new' | null>(null);

  async function remove(row: BlockRow) {
    const ok = await confirm({
      title: `Delete "${row.rowLabel}"?`,
      message: 'Its plants, pest records and tests are kept; they just lose their row.',
    });
    if (!ok) return;
    try {
      await rowsApi.remove(farmId, blockId, row.rowId);
      toast('Row deleted');
      await reloadRows();
    } catch (err) {
      toast(err instanceof ApiError ? err.message : 'Could not delete the row.', 'error');
    }
  }

  if (rowsError) return <ErrorState message={rowsError} onRetry={reloadRows} />;

  // The longest row is called out, since the client's irrigation map is laid out from Row 1 (the longest).
  const longest = rows.reduce<BlockRow | null>((best, r) => (r.lengthM !== null && (!best || r.lengthM > (best.lengthM ?? 0)) ? r : best), null);

  return (
    <section>
      <div className="toolbar">
        <p className="muted small">Rows and posts are both numbered. A plant&apos;s post is its number along the row.</p>
        <div className="toolbar-spacer" />
        <Button variant="accent" icon={<Plus size={18} />} onClick={() => setEditing('new')}>
          Add row
        </Button>
      </div>

      {!rows.length ? (
        <EmptyState icon={<Rows3 size={48} />} title="No rows yet" message="Add rows to place plants by row and post number." />
      ) : (
        <div className="grid-cards">
          {rows.map((r) => (
            <Card key={r.rowId}>
              <div className="card-head">
                <strong>{r.rowLabel}</strong>
                <div className="badges">
                  {longest?.rowId === r.rowId && <Badge tone="accent">Longest</Badge>}
                  <Badge tone={r.supportType === 'Trellis' ? 'info' : 'success'}>{supportTypeLabel(r.supportType)}</Badge>
                </div>
              </div>
              <DetailList
                rows={(
                  [
                    ['Length', r.lengthM !== null && `${r.lengthM} m`],
                    ['Post spacing', r.postSpacingM !== null && `${r.postSpacingM} m`],
                    ['Row spacing', r.rowSpacingM !== null && `${r.rowSpacingM} m`],
                    ['Bearing', r.orientationDegrees !== null && `${r.orientationDegrees}°`],
                  ] as [string, string | false][]
                ).filter((x): x is [string, string] => !!x[1])}
              />
              {r.notes && <p className="small">{r.notes}</p>}
              <div className="card-actions">
                <Button variant="text" icon={<Sprout size={16} />} onClick={() => setSearch({ tab: 'plants', rowId: String(r.rowId) })}>
                  Plants
                </Button>
                <div className="toolbar-spacer" />
                <IconButton label="Edit row" onClick={() => setEditing(r)}>
                  <Pencil size={18} />
                </IconButton>
                <IconButton label="Delete row" tone="danger" onClick={() => remove(r)}>
                  <Trash2 size={18} />
                </IconButton>
              </div>
            </Card>
          ))}
        </div>
      )}

      {editing && (
        <RowModal
          farmId={farmId}
          blockId={blockId}
          row={editing === 'new' ? null : editing}
          nextSortOrder={rows.reduce((max, r) => Math.max(max, r.sortOrder), 0) + 1}
          onClose={() => setEditing(null)}
          onSaved={() => {
            setEditing(null);
            void reloadRows();
          }}
        />
      )}
    </section>
  );
}

export function RowModal({
  farmId,
  blockId,
  row,
  nextSortOrder,
  line = null,
  onClose,
  onSaved,
}: {
  farmId: number;
  blockId: number;
  row: BlockRow | null;
  nextSortOrder: number;
  /** A row line just drawn on the map (start, end), for a new row. */
  line?: [[number, number], [number, number]] | null;
  onClose: () => void;
  onSaved: () => void;
}) {
  const { toast } = useFeedback();
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [supportType, setSupportType] = useState<SupportType>(row?.supportType ?? 'SinglePost');
  const form = useForm(
    {
      rowLabel: row?.rowLabel ?? `Row ${nextSortOrder}`,
      sortOrder: str(row?.sortOrder ?? nextSortOrder),
      lengthM: str(row?.lengthM),
      postSpacingM: str(row?.postSpacingM),
      rowSpacingM: str(row?.rowSpacingM),
      orientationDegrees: str(row?.orientationDegrees),
      notes: str(row?.notes),
      postCount: '',
    },
    () => ({
      rowLabel: [v.required('Enter a row label'), v.maxLength(100, 'Row label')],
      sortOrder: [v.optionalInt(0, 'Order')],
      lengthM: [v.optionalRange(0, 999_999.99, 'Length')],
      postSpacingM: [v.optionalRange(0, 9_999.99, 'Post spacing')],
      rowSpacingM: [v.optionalRange(0, 9_999.99, 'Row spacing')],
      orientationDegrees: [v.optionalRange(0, 359.99, 'Bearing')],
      postCount: [v.optionalInt(2, 'Number of posts')],
    }),
  );

  // Length to fit posts into: what's typed, else the line drawn (or being drawn) on the map.
  const knownLength =
    numberOrNull(form.values.lengthM) ?? (line ? distanceM(line[0], line[1]) : row ? rowLength(row) : null);

  async function submit(e: FormEvent) {
    e.preventDefault();
    if (!form.validate()) return;
    setSaving(true);
    setError(null);
    const vals = form.values;
    const postCount = numberOrNull(vals.postCount);
    const spacing = postCount && knownLength ? spacingForCount(knownLength, postCount) : numberOrNull(vals.postSpacingM);
    const body = {
      rowLabel: vals.rowLabel.trim(),
      sortOrder: numberOrNull(vals.sortOrder) ?? 0,
      supportType,
      lengthM: numberOrNull(vals.lengthM),
      postSpacingM: spacing,
      rowSpacingM: numberOrNull(vals.rowSpacingM),
      orientationDegrees: numberOrNull(vals.orientationDegrees),
      notes: textOrNull(vals.notes),
      // Keep the line drawn on the map (or the one just drawn); the API works out length/bearing from it if left blank.
      startLatitude: line ? line[0][0] : row?.startLatitude ?? null,
      startLongitude: line ? line[0][1] : row?.startLongitude ?? null,
      endLatitude: line ? line[1][0] : row?.endLatitude ?? null,
      endLongitude: line ? line[1][1] : row?.endLongitude ?? null,
    };
    try {
      if (row) await rowsApi.update(farmId, blockId, row.rowId, body);
      else await rowsApi.create(farmId, blockId, body);
      toast(row ? 'Row saved' : 'Row added');
      onSaved();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Could not save the row.');
      setSaving(false);
    }
  }

  return (
    <Modal
      title={row ? `Edit ${row.rowLabel}` : 'Add row'}
      onClose={onClose}
      footer={
        <>
          <Button variant="text" onClick={onClose}>
            Cancel
          </Button>
          <Button type="submit" form="row-form" loading={saving}>
            Save
          </Button>
        </>
      }
    >
      <form id="row-form" onSubmit={submit} noValidate>
        <ErrorBanner message={error} />
        <div className="grid-2">
          <TextField label="Row label" maxLength={100} {...form.field('rowLabel')} />
          <TextField label="Order" inputMode="numeric" hint="Display order, 1 = first" {...form.field('sortOrder')} />
        </div>
        <ChipGroup label="Support" options={SUPPORT_TYPES} value={supportType} onChange={setSupportType} render={supportTypeLabel} />
        <div className="grid-2">
          <TextField label="Length (m)" inputMode="decimal" {...form.field('lengthM')} />
          <TextField label="Bearing (°)" inputMode="decimal" hint="0 = north" {...form.field('orientationDegrees')} />
          <TextField label="Post spacing (m)" inputMode="decimal" disabled={!!form.values.postCount.trim()} {...form.field('postSpacingM')} />
          <TextField
            label="Number of posts"
            inputMode="numeric"
            hint={
              knownLength
                ? form.values.postCount.trim() && Number(form.values.postCount) >= 2
                  ? `About ${spacingForCount(knownLength, Number(form.values.postCount))} m apart`
                  : 'Or just count the posts; spacing is worked out'
                : 'Needs a length or a line drawn on the map'
            }
            disabled={!knownLength}
            {...form.field('postCount')}
          />
          <TextField label="Row spacing (m)" inputMode="decimal" {...form.field('rowSpacingM')} />
        </div>
        {line && <p className="muted small">Drawn on the map. Leave length and bearing blank to use the drawn line.</p>}
        <TextArea label="Notes" {...form.field('notes')} />
      </form>
    </Modal>
  );
}
