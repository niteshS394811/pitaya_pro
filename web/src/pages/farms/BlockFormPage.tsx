import { useEffect, useMemo, useState, type FormEvent } from 'react';
import { useNavigate, useParams } from 'react-router-dom';
import { ApiError } from '../../api/client';
import { blocksApi, farmsApi } from '../../api/endpoints';
import { LocationPicker, type MapPoint } from '../../components/MapView';
import { Page } from '../../components/Layout';
import { Button, Card, ErrorBanner, ErrorState, Spinner, TextArea, TextField, useFeedback } from '../../components/ui';
import { useForm } from '../../lib/useForm';
import { numberOrNull, str, textOrNull, v } from '../../lib/validators';
import { useResource } from '../../lib/useResource';

const empty = {
  blockName: '',
  area: '',
  latitude: '',
  longitude: '',
  growingSystem: '',
  trellisSystem: '',
  irrigationSystem: '',
  soilType: '',
  mulchingType: '',
  notes: '',
};
const text100 = ['growingSystem', 'trellisSystem', 'irrigationSystem', 'soilType', 'mulchingType'] as const;
const labels: Record<(typeof text100)[number], string> = {
  growingSystem: 'Growing system',
  trellisSystem: 'Trellis system',
  irrigationSystem: 'Irrigation system',
  soilType: 'Soil type',
  mulchingType: 'Mulching type',
};
const hints: Record<(typeof text100)[number], string> = {
  growingSystem: 'Open field, greenhouse, shade structure',
  trellisSystem: 'Concrete posts, timber posts, T-bar…',
  irrigationSystem: 'Drip, spray, manual…',
  soilType: 'Sandy, loam, clay, improved',
  mulchingType: 'Organic, plastic, none',
};

export function BlockFormPage() {
  const params = useParams();
  const farmId = Number(params.farmId);
  const blockId = params.blockId ? Number(params.blockId) : null;
  const isEditing = blockId !== null;
  const navigate = useNavigate();
  const { toast } = useFeedback();
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const existing = useResource(() => (blockId ? blocksApi.get(farmId, blockId) : Promise.resolve(null)), [farmId, blockId]);

  // The farm and its other blocks are shown on the picker so the new pin lands in the right place.
  const farm = useResource(() => farmsApi.get(farmId), [farmId]);
  const siblings = useResource(() => blocksApi.list(farmId), [farmId]);
  const context = useMemo<MapPoint[]>(() => {
    const f = farm.data;
    return [
      ...(f && f.latitude !== null && f.longitude !== null
        ? [{ id: 'farm', lat: f.latitude, lng: f.longitude, label: f.farmName, kind: 'farm' as const }]
        : []),
      ...(siblings.data ?? [])
        .filter((b) => b.blockId !== blockId && b.latitude !== null && b.longitude !== null)
        .map((b) => ({ id: `block-${b.blockId}`, lat: b.latitude!, lng: b.longitude!, label: b.blockName, kind: 'block' as const })),
    ];
  }, [farm.data, siblings.data, blockId]);

  const form = useForm(empty, (vals) => ({
    blockName: [v.required('Enter a block name'), v.maxLength(100, 'Block name')],
    area: [v.optionalRange(0, 99_999_999.99, 'Area')],
    latitude: [v.optionalRange(-90, 90, 'Latitude'), v.pairedWith(vals.longitude, 'Longitude', 'Latitude')],
    longitude: [v.optionalRange(-180, 180, 'Longitude'), v.pairedWith(vals.latitude, 'Latitude', 'Longitude')],
    ...Object.fromEntries(text100.map((k) => [k, [v.maxLength(100, labels[k])]])),
  }));

  const { reset } = form;
  useEffect(() => {
    const b = existing.data;
    if (b) {
      reset({
        blockName: b.blockName,
        area: str(b.area),
        latitude: str(b.latitude),
        longitude: str(b.longitude),
        growingSystem: str(b.growingSystem),
        trellisSystem: str(b.trellisSystem),
        irrigationSystem: str(b.irrigationSystem),
        soilType: str(b.soilType),
        mulchingType: str(b.mulchingType),
        notes: str(b.notes),
      });
    }
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [existing.data]);

  async function submit(e: FormEvent) {
    e.preventDefault();
    if (!form.validate()) return;
    setSaving(true);
    setError(null);
    const vals = form.values;
    const body = {
      blockName: vals.blockName.trim(),
      area: numberOrNull(vals.area),
      latitude: numberOrNull(vals.latitude),
      longitude: numberOrNull(vals.longitude),
      growingSystem: textOrNull(vals.growingSystem),
      trellisSystem: textOrNull(vals.trellisSystem),
      irrigationSystem: textOrNull(vals.irrigationSystem),
      soilType: textOrNull(vals.soilType),
      mulchingType: textOrNull(vals.mulchingType),
      notes: textOrNull(vals.notes),
      boundary: existing.data?.boundary ?? null,
    };
    try {
      const block = blockId ? await blocksApi.update(farmId, blockId, body) : await blocksApi.create(farmId, body);
      toast(isEditing ? 'Block saved' : 'Block added');
      navigate(`/farms/${farmId}/blocks/${block.blockId}`);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Could not save the block.');
      setSaving(false);
    }
  }

  return (
    <Page
      title={isEditing ? 'Edit block' : 'New block'}
      backTo={blockId ? `/farms/${farmId}/blocks/${blockId}` : `/farms/${farmId}`}
    >
      {isEditing && existing.loading ? (
        <Spinner />
      ) : isEditing && existing.error ? (
        <ErrorState message={existing.error.message} onRetry={existing.reload} />
      ) : (
        <Card className="form-card">
          <form onSubmit={submit} noValidate>
            <ErrorBanner message={error} />
            <TextField label="Block name" maxLength={100} {...form.field('blockName')} />
            <TextField label="Area (m²)" inputMode="decimal" {...form.field('area')} />
            <div className="grid-2">
              <TextField label="Latitude" inputMode="decimal" {...form.field('latitude')} />
              <TextField label="Longitude" inputMode="decimal" {...form.field('longitude')} />
            </div>
            <LocationPicker
              lat={numberOrNull(form.values.latitude)}
              lng={numberOrNull(form.values.longitude)}
              context={context}
              onPick={(lat, lng) => {
                form.setValue('latitude', String(lat));
                form.setValue('longitude', String(lng));
              }}
            />
            <div className="grid-2">
              {text100.map((k) => (
                <TextField key={k} label={labels[k]} hint={hints[k]} maxLength={100} {...form.field(k)} />
              ))}
            </div>
            <TextArea label="Notes" {...form.field('notes')} />
            <Button type="submit" block loading={saving}>
              {isEditing ? 'Save changes' : 'Add block'}
            </Button>
          </form>
        </Card>
      )}
    </Page>
  );
}
