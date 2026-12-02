import { Spline, X } from 'lucide-react';
import { useMemo, useState, type FormEvent } from 'react';
import { MapContainer, Marker, Polygon, Tooltip } from 'react-leaflet';
import { useNavigate } from 'react-router-dom';
import { ApiError } from '../../api/client';
import { farmsApi } from '../../api/endpoints';
import type { Farm } from '../../api/types';
import { BaseLayers, DEFAULT_CENTER, DEFAULT_ZOOM, DrawLayer, FitTo, pin } from '../../components/MapView';
import { Button, ErrorBanner, Modal, TextField, useFeedback } from '../../components/ui';
import { areaM2, centroid, formatArea, latLngsToPolygon, polygonToLatLngs, type LatLng } from '../../lib/geo';
import { useForm } from '../../lib/useForm';
import { textOrNull, v } from '../../lib/validators';

/** Every farm on one map (outline, or pin when there's no outline), with "Draw a new farm" by hand. */
export function FarmsOverviewMap({ farms, onCreated }: { farms: Farm[]; onCreated: () => void }) {
  const navigate = useNavigate();
  const [drawing, setDrawing] = useState(false);
  const [drawn, setDrawn] = useState<LatLng[] | null>(null);

  const shapes = useMemo(() => farms.map((f) => ({ farm: f, shape: polygonToLatLngs(f.boundary) })), [farms]);
  const points = useMemo<LatLng[]>(
    () =>
      shapes.flatMap(({ farm, shape }) =>
        shape.length ? shape : farm.latitude !== null && farm.longitude !== null ? [[farm.latitude, farm.longitude] as LatLng] : [],
      ),
    [shapes],
  );

  return (
    <div className="overview-map">
      <div className="map-toolbar">
        {drawing ? (
          <>
            <span className="map-toolbar-hint">
              <Spline size={18} /> Zoom to your farm, then trace around it with your finger or mouse.
            </span>
            <Button variant="outline" icon={<X size={16} />} onClick={() => setDrawing(false)}>
              Cancel
            </Button>
          </>
        ) : (
          <Button variant="outline" icon={<Spline size={16} />} onClick={() => setDrawing(true)}>
            Draw a new farm on the map
          </Button>
        )}
      </div>
      <div className="map-shell" style={{ height: 340 }}>
        <MapContainer center={DEFAULT_CENTER} zoom={DEFAULT_ZOOM} scrollWheelZoom={drawing} className="map">
          <BaseLayers satellite={drawing} />
          <FitTo points={points} fitKey={String(points.length)} maxZoom={16} />
          {shapes.map(({ farm, shape }) =>
            shape.length >= 3 ? (
              <Polygon
                key={farm.farmId}
                positions={shape}
                interactive={!drawing}
                eventHandlers={{ click: () => navigate(`/farms/${farm.farmId}`) }}
                pathOptions={{ color: '#1b4332', weight: 3, fillOpacity: 0.12 }}
              >
                <Tooltip permanent direction="center" className="map-label">
                  {farm.farmName}
                </Tooltip>
              </Polygon>
            ) : farm.latitude !== null && farm.longitude !== null ? (
              <Marker
                key={farm.farmId}
                position={[farm.latitude, farm.longitude]}
                icon={pin('farm')}
                interactive={!drawing}
                eventHandlers={{ click: () => navigate(`/farms/${farm.farmId}`) }}
              >
                <Tooltip>{farm.farmName}</Tooltip>
              </Marker>
            ) : null,
          )}
          <DrawLayer
            mode={drawing ? 'polygon' : null}
            onComplete={(pts) => {
              setDrawing(false);
              setDrawn(pts);
            }}
          />
        </MapContainer>
        {!points.length && !drawing && <div className="map-empty">Draw your farm, or add coordinates to a farm, to see it here.</div>}
      </div>

      {drawn && (
        <NewFarmModal
          points={drawn}
          onClose={() => setDrawn(null)}
          onSaved={(farm) => {
            setDrawn(null);
            onCreated();
            navigate(`/farms/${farm.farmId}/map`);
          }}
        />
      )}
    </div>
  );
}

function NewFarmModal({ points, onClose, onSaved }: { points: LatLng[]; onClose: () => void; onSaved: (farm: Farm) => void }) {
  const { toast } = useFeedback();
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const form = useForm({ farmName: '', region: '' }, () => ({
    farmName: [v.required('Enter a farm name'), v.maxLength(200, 'Farm name')],
    region: [v.maxLength(100, 'Region')],
  }));

  async function submit(e: FormEvent) {
    e.preventDefault();
    if (!form.validate()) return;
    setSaving(true);
    setError(null);
    const [lat, lng] = centroid(points);
    try {
      const farm = await farmsApi.create({
        farmName: form.values.farmName.trim(),
        region: textOrNull(form.values.region),
        address: null,
        climateZone: null,
        latitude: lat,
        longitude: lng,
        boundary: latLngsToPolygon(points),
      });
      toast('Farm created. Now draw its blocks and rows.');
      onSaved(farm);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Could not create the farm.');
      setSaving(false);
    }
  }

  return (
    <Modal
      title="New farm"
      onClose={onClose}
      footer={
        <>
          <Button variant="text" onClick={onClose}>
            Cancel
          </Button>
          <Button type="submit" form="map-farm-form" loading={saving}>
            Create farm
          </Button>
        </>
      }
    >
      <form id="map-farm-form" onSubmit={submit} noValidate>
        <ErrorBanner message={error} />
        <p className="muted small">Drawn area: {formatArea(areaM2(points))}</p>
        <TextField label="Farm name" maxLength={200} {...form.field('farmName')} />
        <TextField label="Region" maxLength={100} {...form.field('region')} />
      </form>
    </Modal>
  );
}
