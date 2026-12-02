import { useEffect, useState, type FormEvent } from 'react';
import { useNavigate, useParams } from 'react-router-dom';
import { ApiError } from '../../api/client';
import { farmsApi } from '../../api/endpoints';
import { Page } from '../../components/Layout';
import { LocationPicker } from '../../components/MapView';
import { Button, Card, ErrorBanner, ErrorState, Spinner, TextField, useFeedback } from '../../components/ui';
import { useForm } from '../../lib/useForm';
import { numberOrNull, str, textOrNull, v } from '../../lib/validators';
import { useResource } from '../../lib/useResource';

const empty = { farmName: '', address: '', latitude: '', longitude: '', region: '', climateZone: '' };

export function FarmFormPage() {
  const { farmId } = useParams();
  const id = farmId ? Number(farmId) : null;
  const isEditing = id !== null;
  const navigate = useNavigate();
  const { toast } = useFeedback();
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const existing = useResource(() => (id ? farmsApi.get(id) : Promise.resolve(null)), [id]);

  const form = useForm(empty, (vals) => ({
    farmName: [v.required('Enter a farm name'), v.maxLength(200, 'Farm name')],
    address: [v.maxLength(500, 'Address')],
    latitude: [v.optionalRange(-90, 90, 'Latitude'), v.pairedWith(vals.longitude, 'Longitude', 'Latitude')],
    longitude: [v.optionalRange(-180, 180, 'Longitude'), v.pairedWith(vals.latitude, 'Latitude', 'Longitude')],
    region: [v.maxLength(100, 'Region')],
    climateZone: [v.maxLength(100, 'Climate zone')],
  }));

  const { reset } = form;
  useEffect(() => {
    const f = existing.data;
    if (f) {
      reset({
        farmName: f.farmName,
        address: str(f.address),
        latitude: str(f.latitude),
        longitude: str(f.longitude),
        region: str(f.region),
        climateZone: str(f.climateZone),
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
      farmName: vals.farmName.trim(),
      address: textOrNull(vals.address),
      latitude: numberOrNull(vals.latitude),
      longitude: numberOrNull(vals.longitude),
      region: textOrNull(vals.region),
      climateZone: textOrNull(vals.climateZone),
      boundary: existing.data?.boundary ?? null,
    };
    try {
      const farm = id ? await farmsApi.update(id, body) : await farmsApi.create(body);
      toast(isEditing ? 'Farm saved' : 'Farm created');
      navigate(`/farms/${farm.farmId}`);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Could not save the farm.');
      setSaving(false);
    }
  }

  return (
    <Page title={isEditing ? 'Edit farm' : 'New farm'} backTo={id ? `/farms/${id}` : '/farms'}>
      {isEditing && existing.loading ? (
        <Spinner />
      ) : isEditing && existing.error ? (
        <ErrorState message={existing.error.message} onRetry={existing.reload} />
      ) : (
        <Card className="form-card">
          <form onSubmit={submit} noValidate>
            <ErrorBanner message={error} />
            <TextField label="Farm name" maxLength={200} {...form.field('farmName')} />
            <TextField label="Address" maxLength={500} {...form.field('address')} />
            <div className="grid-2">
              <TextField label="Latitude" inputMode="decimal" {...form.field('latitude')} />
              <TextField label="Longitude" inputMode="decimal" {...form.field('longitude')} />
            </div>
            <LocationPicker
              lat={numberOrNull(form.values.latitude)}
              lng={numberOrNull(form.values.longitude)}
              onPick={(lat, lng) => {
                form.setValue('latitude', String(lat));
                form.setValue('longitude', String(lng));
              }}
            />
            <div className="grid-2">
              <TextField label="Region" maxLength={100} {...form.field('region')} />
              <TextField label="Climate zone" maxLength={100} {...form.field('climateZone')} />
            </div>
            <Button type="submit" block loading={saving}>
              {isEditing ? 'Save changes' : 'Create farm'}
            </Button>
          </form>
        </Card>
      )}
    </Page>
  );
}
