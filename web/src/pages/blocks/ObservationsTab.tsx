import { BarChart3, Plus } from 'lucide-react';
import { useState, type FormEvent } from 'react';
import { ApiError } from '../../api/client';
import { observationsApi, plantsApi } from '../../api/endpoints';
import { GROWTH_LEVELS, STAGES, type Plant } from '../../api/types';
import { Badge, Button, Card, EmptyState, ErrorBanner, ErrorState, Modal, SelectField, Spinner, TextArea, TextField, useFeedback } from '../../components/ui';
import { formatDate, today } from '../../lib/format';
import { useForm } from '../../lib/useForm';
import { numberOrNull, textOrNull, v } from '../../lib/validators';
import { useResource } from '../../lib/useResource';
import { plantLabel, type BlockTabProps } from './blockShared';

const stageTone = ['info', 'accent', 'success', 'primary', 'neutral'];

export function ObservationsTab({ farmId, blockId, rows }: BlockTabProps) {
  const observations = useResource(() => observationsApi.list(farmId, blockId), [farmId, blockId]);
  const plants = useResource(() => plantsApi.list(farmId, blockId), [farmId, blockId]);
  const [adding, setAdding] = useState(false);
  const plantById = new Map((plants.data ?? []).map((p) => [p.plantId, p]));

  return (
    <section>
      <div className="toolbar">
        <p className="muted small">Bud, flower and fruit counts over time, like the tracker spreadsheet.</p>
        <div className="toolbar-spacer" />
        <Button variant="accent" icon={<Plus size={18} />} onClick={() => setAdding(true)}>
          Add observation
        </Button>
      </div>

      {observations.loading && !observations.data ? (
        <Spinner />
      ) : observations.error ? (
        <ErrorState message={observations.error.message} onRetry={observations.reload} />
      ) : !observations.data?.length ? (
        <EmptyState icon={<BarChart3 size={48} />} title="No observations recorded yet" />
      ) : (
        <div className="list">
          {observations.data.map((o) => {
            const plant = o.plantId ? plantById.get(o.plantId) : undefined;
            return (
              <Card key={o.observationId}>
                <div className="card-head">
                  <strong>{formatDate(o.observationDate)}</strong>
                  <div className="badges">
                    {o.stage !== null && <Badge tone={stageTone[o.stage]}>{STAGES[o.stage]}</Badge>}
                    {o.growth !== null && <Badge tone="neutral">Growth: {GROWTH_LEVELS[o.growth]}</Badge>}
                  </div>
                </div>
                {plant && <p className="muted small">{plantLabel(plant, rows)}</p>}
                <div className="counts">
                  <Count label="Buds" value={o.budCount} />
                  <Count label="Flowers" value={o.flowerCount} />
                  <Count label="Fruit" value={o.fruitCount} />
                </div>
                {o.notes && <p className="small italic">{o.notes}</p>}
              </Card>
            );
          })}
        </div>
      )}

      {adding && (
        <AddObservationModal
          farmId={farmId}
          blockId={blockId}
          plants={plants.data ?? []}
          rows={rows}
          onClose={() => setAdding(false)}
          onSaved={() => {
            setAdding(false);
            void observations.reload();
          }}
        />
      )}
    </section>
  );
}

function Count({ label, value }: { label: string; value: number | null }) {
  return (
    <div className="count">
      <span className="count-value">{value ?? '–'}</span>
      <span className="count-label">{label}</span>
    </div>
  );
}

export function AddObservationModal({
  farmId,
  blockId,
  plants,
  rows,
  defaultPlantId = null,
  onClose,
  onSaved,
}: Pick<BlockTabProps, 'farmId' | 'blockId' | 'rows'> & { plants: Plant[]; defaultPlantId?: number | null; onClose: () => void; onSaved: () => void }) {
  const { toast } = useFeedback();
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const form = useForm(
    { observationDate: today(), plantId: defaultPlantId ? String(defaultPlantId) : '', stage: '0', growth: '1', budCount: '', flowerCount: '', fruitCount: '', notes: '' },
    () => ({
      observationDate: [v.required('Pick a date')],
      budCount: [v.optionalInt(0, 'Bud count')],
      flowerCount: [v.optionalInt(0, 'Flower count')],
      fruitCount: [v.optionalInt(0, 'Fruit count')],
    }),
  );

  async function submit(e: FormEvent) {
    e.preventDefault();
    if (!form.validate()) return;
    setSaving(true);
    setError(null);
    const vals = form.values;
    try {
      await observationsApi.create(farmId, blockId, {
        observationDate: vals.observationDate,
        plantId: numberOrNull(vals.plantId),
        varietyId: null,
        stage: numberOrNull(vals.stage),
        growth: numberOrNull(vals.growth),
        budCount: numberOrNull(vals.budCount),
        flowerCount: numberOrNull(vals.flowerCount),
        fruitCount: numberOrNull(vals.fruitCount),
        notes: textOrNull(vals.notes),
      });
      toast('Observation added');
      onSaved();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Could not add the observation.');
      setSaving(false);
    }
  }

  return (
    <Modal
      title="Add observation"
      onClose={onClose}
      footer={
        <>
          <Button variant="text" onClick={onClose}>
            Cancel
          </Button>
          <Button type="submit" form="obs-form" loading={saving}>
            Save
          </Button>
        </>
      }
    >
      <form id="obs-form" onSubmit={submit} noValidate>
        <ErrorBanner message={error} />
        <div className="grid-2">
          <TextField label="Date" type="date" {...form.field('observationDate')} />
          <SelectField label="Plant (optional)" {...form.field('plantId')}>
            <option value="">Whole block</option>
            {plants.map((p) => (
              <option key={p.plantId} value={p.plantId}>
                {plantLabel(p, rows)}
              </option>
            ))}
          </SelectField>
          <SelectField label="Stage" {...form.field('stage')}>
            <option value="">Not recorded</option>
            {STAGES.map((s, i) => (
              <option key={s} value={i}>
                {s}
              </option>
            ))}
          </SelectField>
          <SelectField label="Growth" {...form.field('growth')}>
            <option value="">Not recorded</option>
            {GROWTH_LEVELS.map((g, i) => (
              <option key={g} value={i}>
                {g}
              </option>
            ))}
          </SelectField>
        </div>
        <div className="grid-3">
          <TextField label="Buds" inputMode="numeric" {...form.field('budCount')} />
          <TextField label="Flowers" inputMode="numeric" {...form.field('flowerCount')} />
          <TextField label="Fruit" inputMode="numeric" {...form.field('fruitCount')} />
        </div>
        <TextArea label="Notes" {...form.field('notes')} />
      </form>
    </Modal>
  );
}
