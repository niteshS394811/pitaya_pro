import { Plus, Sprout } from 'lucide-react';
import { useState, type FormEvent } from 'react';
import { useSearchParams } from 'react-router-dom';
import { ApiError } from '../../api/client';
import { plantsApi } from '../../api/endpoints';
import { Badge, Button, Card, EmptyState, ErrorBanner, ErrorState, Modal, SelectField, Spinner, TextArea, TextField, useFeedback } from '../../components/ui';
import { formatDate, joinParts, today } from '../../lib/format';
import { useForm } from '../../lib/useForm';
import { numberOrNull, textOrNull, v } from '../../lib/validators';
import { useResource } from '../../lib/useResource';
import { plantLabel, type BlockTabProps } from './blockShared';

export function PlantsTab({ farmId, blockId, rows }: BlockTabProps) {
  const [search, setSearch] = useSearchParams();
  const rowFilter = search.get('rowId') ? Number(search.get('rowId')) : null;
  const plants = useResource(() => plantsApi.list(farmId, blockId, rowFilter), [farmId, blockId, rowFilter]);
  const [adding, setAdding] = useState(false);

  const setRowFilter = (value: string) => {
    const next = new URLSearchParams(search);
    if (value) next.set('rowId', value);
    else next.delete('rowId');
    setSearch(next, { replace: true });
  };

  return (
    <section>
      <div className="toolbar">
        {rows.length > 0 && (
          <SelectField label="Row" value={rowFilter ?? ''} onChange={(e) => setRowFilter(e.target.value)}>
            <option value="">All rows</option>
            {rows.map((r) => (
              <option key={r.rowId} value={r.rowId}>
                {r.rowLabel}
              </option>
            ))}
          </SelectField>
        )}
        <div className="toolbar-spacer" />
        <Button variant="accent" icon={<Plus size={18} />} onClick={() => setAdding(true)}>
          Add plant
        </Button>
      </div>

      {plants.loading && !plants.data ? (
        <Spinner />
      ) : plants.error ? (
        <ErrorState message={plants.error.message} onRetry={plants.reload} />
      ) : !plants.data?.length ? (
        <EmptyState icon={<Sprout size={48} />} title={rowFilter ? 'No plants in this row yet' : 'No plants in this block yet'} />
      ) : (
        <div className="grid-cards">
          {plants.data.map((p) => (
            <Card key={p.plantId}>
              <div className="card-head">
                <strong>{plantLabel(p, rows)}</strong>
                <Badge tone={p.status === 'Active' ? 'success' : 'neutral'}>{p.status}</Badge>
              </div>
              <p className="muted small">
                {joinParts([p.source && `Source: ${p.source}`, p.plantingDate && `Planted ${formatDate(p.plantingDate)}`]) || `Plant #${p.plantId}`}
              </p>
              {p.notes && <p className="small">{p.notes}</p>}
            </Card>
          ))}
        </div>
      )}

      {adding && (
        <AddPlantModal
          farmId={farmId}
          blockId={blockId}
          rows={rows}
          defaultRowId={rowFilter}
          onClose={() => setAdding(false)}
          onSaved={() => {
            setAdding(false);
            void plants.reload();
          }}
        />
      )}
    </section>
  );
}

function AddPlantModal({
  farmId,
  blockId,
  rows,
  defaultRowId,
  onClose,
  onSaved,
}: Pick<BlockTabProps, 'farmId' | 'blockId' | 'rows'> & { defaultRowId: number | null; onClose: () => void; onSaved: () => void }) {
  const { toast } = useFeedback();
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const form = useForm(
    { rowId: defaultRowId ? String(defaultRowId) : '', positionInRow: '', plantingDate: today(), status: 'Active', source: '', notes: '' },
    () => ({
      positionInRow: [v.optionalInt(1, 'Post number')],
      status: [v.maxLength(50, 'Status')],
      source: [v.maxLength(100, 'Source')],
    }),
  );

  async function submit(e: FormEvent) {
    e.preventDefault();
    if (!form.validate()) return;
    setSaving(true);
    setError(null);
    const vals = form.values;
    try {
      await plantsApi.create(farmId, blockId, {
        rowId: numberOrNull(vals.rowId),
        positionInRow: numberOrNull(vals.positionInRow),
        plantingDate: vals.plantingDate || null,
        status: textOrNull(vals.status),
        source: textOrNull(vals.source),
        notes: textOrNull(vals.notes),
        varietyId: null,
      });
      toast('Plant added');
      onSaved();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Could not add the plant.');
      setSaving(false);
    }
  }

  return (
    <Modal
      title="Add plant"
      onClose={onClose}
      footer={
        <>
          <Button variant="text" onClick={onClose}>
            Cancel
          </Button>
          <Button type="submit" form="plant-form" loading={saving}>
            Save
          </Button>
        </>
      }
    >
      <form id="plant-form" onSubmit={submit} noValidate>
        <ErrorBanner message={error} />
        <div className="grid-2">
          <SelectField label="Row" {...form.field('rowId')}>
            <option value="">No row</option>
            {rows.map((r) => (
              <option key={r.rowId} value={r.rowId}>
                {r.rowLabel}
              </option>
            ))}
          </SelectField>
          <TextField label="Post number" inputMode="numeric" hint="1, 2, 3… along the row" {...form.field('positionInRow')} />
        </div>
        <div className="grid-2">
          <TextField label="Planting date" type="date" {...form.field('plantingDate')} />
          <TextField label="Status" maxLength={50} {...form.field('status')} />
        </div>
        <TextField label="Source" maxLength={100} hint="Where it came from, e.g. Lees, Karon" {...form.field('source')} />
        <TextArea label="Notes" {...form.field('notes')} />
      </form>
    </Modal>
  );
}
