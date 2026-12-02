import { Bug, Pencil, Plus, Trash2 } from 'lucide-react';
import { useState, type FormEvent } from 'react';
import { ApiError } from '../../api/client';
import { pestsApi, plantsApi } from '../../api/endpoints';
import { KNOWN_PESTS, SEVERITIES, type PestObservation, type Plant, type Severity } from '../../api/types';
import {
  Badge,
  Button,
  Card,
  ChipGroup,
  EmptyState,
  ErrorBanner,
  ErrorState,
  IconButton,
  Modal,
  SelectField,
  Spinner,
  TextArea,
  TextField,
  useFeedback,
} from '../../components/ui';
import { formatDate, joinParts, today } from '../../lib/format';
import { useForm } from '../../lib/useForm';
import { numberOrNull, str, textOrNull, v } from '../../lib/validators';
import { useResource } from '../../lib/useResource';
import { plantLabel, type BlockTabProps } from './blockShared';

export const severityTone = (s: string) => (s === 'Infestation' ? 'error' : s === 'Concern' ? 'warning' : 'info');

export function PestsTab({ farmId, blockId, rows }: BlockTabProps) {
  const [severity, setSeverity] = useState('');
  const [rowId, setRowId] = useState('');
  const pests = useResource(
    () => pestsApi.list(farmId, blockId, { severity: severity || null, rowId: numberOrNull(rowId) }),
    [farmId, blockId, severity, rowId],
  );
  const plants = useResource(() => plantsApi.list(farmId, blockId), [farmId, blockId]);
  const { confirm, toast } = useFeedback();
  const [editing, setEditing] = useState<PestObservation | 'new' | null>(null);
  const plantById = new Map((plants.data ?? []).map((p) => [p.plantId, p]));
  const rowById = new Map(rows.map((r) => [r.rowId, r]));

  async function remove(p: PestObservation) {
    const ok = await confirm({ title: 'Delete this record?', message: `${p.pestName} on ${formatDate(p.observationDate)}. This cannot be undone.` });
    if (!ok) return;
    try {
      await pestsApi.remove(farmId, blockId, p.pestObservationId);
      toast('Record deleted');
      await pests.reload();
    } catch (err) {
      toast(err instanceof ApiError ? err.message : 'Could not delete the record.', 'error');
    }
  }

  return (
    <section>
      <div className="toolbar">
        <SelectField label="Level" value={severity} onChange={(e) => setSeverity(e.target.value)}>
          <option value="">All levels</option>
          {SEVERITIES.map((s) => (
            <option key={s}>{s}</option>
          ))}
        </SelectField>
        {rows.length > 0 && (
          <SelectField label="Row" value={rowId} onChange={(e) => setRowId(e.target.value)}>
            <option value="">All rows</option>
            {rows.map((r) => (
              <option key={r.rowId} value={r.rowId}>
                {r.rowLabel}
              </option>
            ))}
          </SelectField>
        )}
        <div className="toolbar-spacer" />
        <Button variant="accent" icon={<Plus size={18} />} onClick={() => setEditing('new')}>
          Record sighting
        </Button>
      </div>

      {pests.loading && !pests.data ? (
        <Spinner />
      ) : pests.error ? (
        <ErrorState message={pests.error.message} onRetry={pests.reload} />
      ) : !pests.data?.length ? (
        <EmptyState
          icon={<Bug size={48} />}
          title={severity || rowId ? 'Nothing matches these filters' : 'No pests or disease recorded'}
          message="Record a sighting as Present, Concern or Infestation, with the treatment used."
        />
      ) : (
        <div className="list">
          {pests.data.map((p) => {
            const plant = p.plantId ? plantById.get(p.plantId) : undefined;
            const where = plant ? plantLabel(plant, rows) : p.rowId ? rowById.get(p.rowId)?.rowLabel : 'Whole block';
            return (
              <Card key={p.pestObservationId} className={`severity-card tone-${severityTone(p.severity)}`}>
                <div className="card-head">
                  <div>
                    <strong>{p.pestName}</strong>
                    <p className="muted small">{joinParts([formatDate(p.observationDate), where])}</p>
                  </div>
                  <div className="badges">
                    <Badge tone={severityTone(p.severity)}>{p.severity}</Badge>
                    <IconButton label="Edit record" onClick={() => setEditing(p)}>
                      <Pencil size={18} />
                    </IconButton>
                    <IconButton label="Delete record" tone="danger" onClick={() => remove(p)}>
                      <Trash2 size={18} />
                    </IconButton>
                  </div>
                </div>
                {p.treatment ? (
                  <p className="small">
                    <span className="label-inline">Treatment</span> {p.treatment}
                    {p.treatmentDate && <span className="muted"> · {formatDate(p.treatmentDate)}</span>}
                  </p>
                ) : (
                  <p className="small muted">No treatment recorded</p>
                )}
                {p.notes && <p className="small italic">{p.notes}</p>}
              </Card>
            );
          })}
        </div>
      )}

      {editing && (
        <PestModal
          farmId={farmId}
          blockId={blockId}
          rows={rows}
          plants={plants.data ?? []}
          record={editing === 'new' ? null : editing}
          onClose={() => setEditing(null)}
          onSaved={() => {
            setEditing(null);
            void pests.reload();
          }}
        />
      )}
    </section>
  );
}

export function PestModal({
  farmId,
  blockId,
  rows,
  plants,
  record,
  defaults,
  onClose,
  onSaved,
}: Pick<BlockTabProps, 'farmId' | 'blockId' | 'rows'> & {
  plants: Plant[];
  record: PestObservation | null;
  /** Row/plant to start with for a new record (e.g. the post tapped on the map). */
  defaults?: { rowId?: number | null; plantId?: number | null };
  onClose: () => void;
  onSaved: () => void;
}) {
  const { toast } = useFeedback();
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [severity, setSeverity] = useState<Severity>(record?.severity ?? 'Present');
  const form = useForm(
    {
      observationDate: record?.observationDate ?? today(),
      pestName: record?.pestName ?? '',
      rowId: str(record ? record.rowId : defaults?.rowId),
      plantId: str(record ? record.plantId : defaults?.plantId),
      treatment: str(record?.treatment),
      treatmentDate: str(record?.treatmentDate),
      notes: str(record?.notes),
    },
    () => ({
      observationDate: [v.required('Pick a date')],
      pestName: [v.required('Enter the pest or disease'), v.maxLength(100, 'Name')],
    }),
  );

  // Picking a plant in a row sets the row too; the row list narrows the plant list.
  const rowPlants = form.values.rowId ? plants.filter((p) => String(p.rowId) === form.values.rowId) : plants;
  const onPlant = (plantId: string) => {
    form.setValue('plantId', plantId);
    const plant = plants.find((p) => String(p.plantId) === plantId);
    if (plant?.rowId) form.setValue('rowId', String(plant.rowId));
  };

  async function submit(e: FormEvent) {
    e.preventDefault();
    if (!form.validate()) return;
    setSaving(true);
    setError(null);
    const vals = form.values;
    const body = {
      observationDate: vals.observationDate,
      pestName: vals.pestName.trim(),
      severity,
      rowId: numberOrNull(vals.rowId),
      plantId: numberOrNull(vals.plantId),
      treatment: textOrNull(vals.treatment),
      treatmentDate: vals.treatmentDate || null,
      notes: textOrNull(vals.notes),
    };
    try {
      if (record) await pestsApi.update(farmId, blockId, record.pestObservationId, body);
      else await pestsApi.create(farmId, blockId, body);
      toast(record ? 'Record saved' : 'Sighting recorded');
      onSaved();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Could not save the record.');
      setSaving(false);
    }
  }

  return (
    <Modal
      title={record ? 'Edit pest record' : 'Record pest or disease'}
      onClose={onClose}
      footer={
        <>
          <Button variant="text" onClick={onClose}>
            Cancel
          </Button>
          <Button type="submit" form="pest-form" loading={saving}>
            Save
          </Button>
        </>
      }
    >
      <form id="pest-form" onSubmit={submit} noValidate>
        <ErrorBanner message={error} />
        <TextField label="Pest or disease" maxLength={100} list="known-pests" hint="Pick a common one or type your own" {...form.field('pestName')} />
        <datalist id="known-pests">
          {KNOWN_PESTS.map((p) => (
            <option key={p} value={p} />
          ))}
        </datalist>
        <div className="chips quick-picks">
          {KNOWN_PESTS.map((p) => (
            <button type="button" key={p} className={`chip small${form.values.pestName === p ? ' selected' : ''}`} onClick={() => form.setValue('pestName', p)}>
              {p}
            </button>
          ))}
        </div>
        <ChipGroup label="Level" options={SEVERITIES} value={severity} onChange={setSeverity} toneOf={severityTone} />
        <div className="grid-2">
          <TextField label="Date seen" type="date" {...form.field('observationDate')} />
          <SelectField
            label="Row"
            {...form.field('rowId')}
            onChange={(e) => {
              form.setValue('rowId', e.target.value);
              form.setValue('plantId', '');
            }}
          >
            <option value="">Whole block</option>
            {rows.map((r) => (
              <option key={r.rowId} value={r.rowId}>
                {r.rowLabel}
              </option>
            ))}
          </SelectField>
        </div>
        <SelectField label="Plant / post (optional)" {...form.field('plantId')} onChange={(e) => onPlant(e.target.value)}>
          <option value="">Not a single plant</option>
          {rowPlants.map((p) => (
            <option key={p.plantId} value={p.plantId}>
              {plantLabel(p, rows)}
            </option>
          ))}
        </SelectField>
        <div className="grid-2">
          <TextField label="Treatment used" hint="Product, method, dose" {...form.field('treatment')} />
          <TextField label="Treatment date" type="date" {...form.field('treatmentDate')} />
        </div>
        <TextArea label="Notes" {...form.field('notes')} />
      </form>
    </Modal>
  );
}
