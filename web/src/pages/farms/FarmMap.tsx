import L from 'leaflet';
import {
  ChevronLeft,
  ChevronRight,
  Eraser,
  ExternalLink,
  LayoutGrid,
  Map as MapIcon,
  MousePointer2,
  Pencil,
  Rows3,
  Spline,
  Sprout,
  X,
  ZoomIn,
} from 'lucide-react';
import { Fragment, useCallback, useEffect, useMemo, useRef, useState, type FormEvent, type ReactNode } from 'react';
import { CircleMarker, MapContainer, Marker, Polygon, Polyline, Tooltip, useMapEvents } from 'react-leaflet';
import { useNavigate } from 'react-router-dom';
import { ApiError } from '../../api/client';
import { blocksApi, farmsApi, observationsApi, pestsApi, plantsApi, rowsApi } from '../../api/endpoints';
import { GROWTH_LEVELS, STAGES, type BlockRow, type Farm, type FarmBlock, type PestObservation, type Plant, type PlantObservation } from '../../api/types';
import { BaseLayers, DEFAULT_CENTER, DEFAULT_ZOOM, DrawLayer, FitTo, pin, type DrawMode } from '../../components/MapView';
import { Badge, Button, Card, DetailList, ErrorBanner, ErrorState, Modal, SelectField, Spinner, TextField, useFeedback } from '../../components/ui';
import { formatDate, joinParts, supportTypeLabel, today } from '../../lib/format';
import {
  areaM2,
  centroid,
  contains,
  formatArea,
  latLngsToPolygon,
  polygonToLatLngs,
  rowLength,
  rowLine,
  rowPosts,
  spacingForCount,
  type LatLng,
} from '../../lib/geo';
import { blockInput, farmInput, rowInput } from '../../lib/inputs';
import { useForm } from '../../lib/useForm';
import { textOrNull, v } from '../../lib/validators';
import { useResource } from '../../lib/useResource';
import { AddObservationModal } from '../blocks/ObservationsTab';
import { PestModal, severityTone } from '../blocks/PestsTab';
import { RowModal } from '../blocks/RowsTab';

interface BlockData {
  block: FarmBlock;
  rows: BlockRow[];
  plants: Plant[];
  pests: PestObservation[];
  observations: PlantObservation[];
}
interface FarmMapData {
  farm: Farm;
  blocks: BlockData[];
}

/** Everything the map shows, loaded live. Parts that fail (e.g. not deployed yet) just show nothing. */
async function loadFarmMap(farmId: number): Promise<FarmMapData> {
  const [farm, blocks] = await Promise.all([farmsApi.get(farmId), blocksApi.list(farmId)]);
  const perBlock = await Promise.all(
    blocks.map(async (block) => {
      const [rows, plants, pests, observations] = await Promise.all([
        rowsApi.list(farmId, block.blockId).catch(() => [] as BlockRow[]),
        plantsApi.list(farmId, block.blockId).catch(() => [] as Plant[]),
        pestsApi.list(farmId, block.blockId).catch(() => [] as PestObservation[]),
        observationsApi.list(farmId, block.blockId).catch(() => [] as PlantObservation[]),
      ]);
      return { block, rows, plants, pests, observations };
    }),
  );
  return { farm, blocks: perBlock };
}

const COLORS = { farm: '#1b4332', block: '#e85d04', row: '#2d6a4f', selected: '#1976d2', error: '#d32f2f', warning: '#f48c06', info: '#1976d2' };
/** Posts are drawn from this zoom in; further out they'd sit on top of each other. */
const POSTS_ZOOM = 18;
const LABELS_ZOOM = 20;

type Selection =
  | { kind: 'farm' }
  | { kind: 'block'; blockId: number }
  | { kind: 'row'; blockId: number; rowId: number }
  | { kind: 'post'; blockId: number; rowId: number; post: number }
  | null;
type Tool =
  | { kind: 'farm-outline' }
  | { kind: 'new-block' }
  | { kind: 'block-outline'; blockId: number }
  | { kind: 'new-row'; blockId?: number }
  | { kind: 'row-line'; blockId: number; rowId: number }
  | null;

const toolMode = (tool: Tool): DrawMode => (!tool ? null : tool.kind === 'new-row' || tool.kind === 'row-line' ? 'line' : 'polygon');

const toolHint: Record<NonNullable<Tool>['kind'], string> = {
  'farm-outline': 'Trace around the whole farm with your finger or mouse, then let go.',
  'new-block': 'Trace around the new block, then let go.',
  'block-outline': 'Trace the block’s new outline, then let go.',
  'new-row': 'Drag along the row, from post 1 to the far end.',
  'row-line': 'Drag the row again, from post 1 to the far end.',
};

const plantName = (row: BlockRow, post: number) => `${row.rowLabel} · Post ${post}`;
const latestPestFor = (b: BlockData, plantId: number) => b.pests.find((p) => p.plantId === plantId); // API: newest first
const latestObsFor = (b: BlockData, plantId: number) => b.observations.find((o) => o.plantId === plantId);

function ZoomWatcher({ onZoom }: { onZoom: (zoom: number) => void }) {
  const map = useMapEvents({ zoomend: () => onZoom(map.getZoom()) });
  useEffect(() => onZoom(map.getZoom()), [map, onZoom]);
  return null;
}

export function FarmMap({ farmId, editable = false, height = 560 }: { farmId: number; editable?: boolean; height?: number }) {
  const navigate = useNavigate();
  const { confirm, toast } = useFeedback();
  const data = useResource(() => loadFarmMap(farmId), [farmId]);
  const [map, setMap] = useState<L.Map | null>(null);
  const [zoom, setZoom] = useState(DEFAULT_ZOOM);
  const [selection, setSelection] = useState<Selection>(null);
  const [tool, setTool] = useState<Tool>(null);
  const [quickPlant, setQuickPlant] = useState(false);
  const [pendingBlock, setPendingBlock] = useState<LatLng[] | null>(null);
  const [pendingRow, setPendingRow] = useState<{ line: [LatLng, LatLng]; blockId: number | null } | null>(null);
  const [busy, setBusy] = useState(false);
  const panelRef = useRef<HTMLElement>(null);

  const d = data.data;
  const farmShape = useMemo(() => polygonToLatLngs(d?.farm.boundary), [d]);
  const blockShapes = useMemo(() => new Map((d?.blocks ?? []).map((b) => [b.block.blockId, polygonToLatLngs(b.block.boundary)])), [d]);

  const allPoints = useMemo<LatLng[]>(() => {
    if (!d) return [];
    const pts: LatLng[] = [...farmShape];
    if (!farmShape.length && d.farm.latitude !== null && d.farm.longitude !== null) pts.push([d.farm.latitude, d.farm.longitude]);
    for (const b of d.blocks) {
      const shape = blockShapes.get(b.block.blockId) ?? [];
      pts.push(...shape);
      if (!shape.length && b.block.latitude !== null && b.block.longitude !== null) pts.push([b.block.latitude, b.block.longitude]);
      for (const r of b.rows) {
        const line = rowLine(r);
        if (line) pts.push(...line);
      }
    }
    return pts;
  }, [d, farmShape, blockShapes]);
  const [fitKey] = useState(() => String(Date.now()));
  const hasRowLines = !!d?.blocks.some((b) => b.rows.some((r) => rowLine(r)));

  // On a phone the panel sits under the map: bring it into view when something is picked.
  useEffect(() => {
    if (selection && window.matchMedia('(max-width: 900px)').matches) panelRef.current?.scrollIntoView({ behavior: 'smooth', block: 'start' });
  }, [selection]);

  const run = useCallback(
    async (work: () => Promise<unknown>, success: string) => {
      setBusy(true);
      try {
        await work();
        toast(success);
        await data.reload();
      } catch (err) {
        toast(err instanceof ApiError ? err.message : 'Could not save the change.', 'error');
      } finally {
        setBusy(false);
      }
    },
    [data, toast],
  );

  const zoomToRow = useCallback(
    (row: BlockRow) => {
      const line = rowLine(row);
      if (map && line) map.fitBounds(L.latLngBounds(line), { padding: [30, 30], maxZoom: 21 });
    },
    [map],
  );

  /** Quick plant: one tap on an empty post plants it today. Added locally, no full reload. */
  const plantAt = useCallback(
    async (blockId: number, row: BlockRow, post: number) => {
      try {
        const plant = await plantsApi.create(farmId, blockId, {
          rowId: row.rowId,
          positionInRow: post,
          plantingDate: today(),
          status: 'Active',
          source: null,
          notes: null,
          varietyId: null,
        });
        data.mutate((cur) => ({
          ...cur,
          blocks: cur.blocks.map((b) => (b.block.blockId === blockId ? { ...b, plants: [...b.plants, plant] } : b)),
        }));
        toast(`Planted ${plantName(row, post)}`);
      } catch (err) {
        toast(err instanceof ApiError ? err.message : 'Could not add the plant.', 'error');
      }
    },
    [farmId, data, toast],
  );

  const onDrawn = useCallback(
    (points: LatLng[]) => {
      if (!d || !tool) return;
      const current = tool;
      setTool(null);
      if (current.kind === 'farm-outline') {
        const [lat, lng] = centroid(points);
        void run(
          () =>
            farmsApi.update(farmId, {
              ...farmInput(d.farm),
              boundary: latLngsToPolygon(points),
              latitude: d.farm.latitude ?? lat,
              longitude: d.farm.longitude ?? lng,
            }),
          'Farm outline saved',
        );
        setSelection({ kind: 'farm' });
      } else if (current.kind === 'new-block') {
        setPendingBlock(points);
      } else if (current.kind === 'block-outline') {
        const b = d.blocks.find((x) => x.block.blockId === current.blockId)?.block;
        if (!b) return;
        const [lat, lng] = centroid(points);
        void run(
          () =>
            blocksApi.update(farmId, b.blockId, {
              ...blockInput(b),
              boundary: latLngsToPolygon(points),
              latitude: lat,
              longitude: lng,
              area: Math.round(areaM2(points) * 100) / 100,
            }),
          'Block outline saved',
        );
      } else if (current.kind === 'new-row') {
        const line = [points[0], points[1]] as [LatLng, LatLng];
        const mid: LatLng = [(line[0][0] + line[1][0]) / 2, (line[0][1] + line[1][1]) / 2];
        // Which block? The outline under the row's middle, else the one picked, else the only one.
        const inside = d.blocks.find((b) => {
          const shape = blockShapes.get(b.block.blockId) ?? [];
          return shape.length >= 3 && contains(shape, mid);
        });
        const blockId = inside?.block.blockId ?? current.blockId ?? (d.blocks.length === 1 ? d.blocks[0].block.blockId : null);
        setPendingRow({ line, blockId });
      } else if (current.kind === 'row-line') {
        const r = d.blocks.find((x) => x.block.blockId === current.blockId)?.rows.find((x) => x.rowId === current.rowId);
        if (!r) return;
        void run(
          () =>
            rowsApi.update(farmId, current.blockId, current.rowId, {
              ...rowInput(r),
              startLatitude: points[0][0],
              startLongitude: points[0][1],
              endLatitude: points[1][0],
              endLongitude: points[1][1],
              orientationDegrees: null, // redrawn: let the API measure the new bearing
            }),
          'Row line saved',
        );
      }
    },
    [d, tool, farmId, run, blockShapes],
  );

  if (data.loading && !d) return <Spinner />;
  if (data.error || !d) return <ErrorState message={data.error?.message ?? 'Could not load the map.'} onRetry={data.reload} />;

  const selBlock = selection && selection.kind !== 'farm' ? d.blocks.find((b) => b.block.blockId === selection.blockId) : undefined;
  const selRow = selection && (selection.kind === 'row' || selection.kind === 'post') ? selBlock?.rows.find((r) => r.rowId === selection.rowId) : undefined;
  const drawing = toolMode(tool);
  const isSel = (s: Selection) => JSON.stringify(s) === JSON.stringify(selection);
  const noGeometry = !allPoints.length;
  const showPosts = zoom >= POSTS_ZOOM;

  return (
    <div className={editable ? 'farm-map editable' : 'farm-map'}>
      {editable && (
        <div className="map-toolbar">
          {tool ? (
            <>
              <span className="map-toolbar-hint">
                <Spline size={18} /> {toolHint[tool.kind]}
              </span>
              <Button variant="outline" icon={<X size={16} />} onClick={() => setTool(null)}>
                Cancel
              </Button>
            </>
          ) : quickPlant ? (
            <>
              <span className="map-toolbar-hint plant">
                <Sprout size={18} /> Quick plant is on: tap an empty post to plant it today. Tap a planted post to see it.
              </span>
              <Button variant="primary" icon={<X size={16} />} onClick={() => setQuickPlant(false)}>
                Done planting
              </Button>
            </>
          ) : (
            <>
              <Button variant="outline" icon={<MapIcon size={16} />} onClick={() => setTool({ kind: 'farm-outline' })} disabled={busy}>
                {d.farm.boundary ? 'Redraw farm' : 'Draw farm outline'}
              </Button>
              <Button variant="outline" icon={<LayoutGrid size={16} />} onClick={() => setTool({ kind: 'new-block' })} disabled={busy}>
                Draw block
              </Button>
              <Button
                variant="outline"
                icon={<Rows3 size={16} />}
                onClick={() => setTool({ kind: 'new-row', blockId: selBlock?.block.blockId })}
                disabled={busy || !d.blocks.length}
                title={d.blocks.length ? undefined : 'Add a block first'}
              >
                Draw row
              </Button>
              <Button
                variant="outline"
                icon={<Sprout size={16} />}
                onClick={() => setQuickPlant(true)}
                disabled={busy || !hasRowLines}
                title={hasRowLines ? undefined : 'Draw a row first'}
              >
                Quick plant
              </Button>
              <span className="muted small map-toolbar-tip">
                <MousePointer2 size={14} /> Tap anything on the map to see it and change it.
              </span>
            </>
          )}
        </div>
      )}

      <div className="farm-map-body">
        <div className="map-shell" style={{ height }}>
          <MapContainer ref={setMap} center={DEFAULT_CENTER} zoom={DEFAULT_ZOOM} maxZoom={21} scrollWheelZoom={editable} className="map">
            <BaseLayers satellite={editable} />
            <FitTo points={allPoints} fitKey={`${fitKey}-${allPoints.length > 0}`} />
            <ZoomWatcher onZoom={setZoom} />

            {/* Remounted when drawing starts/stops so shapes stop catching taps while you draw. */}
            <MapShapes
              key={drawing ? 'drawing' : 'idle'}
              data={d}
              interactive={!drawing}
              farmShape={farmShape}
              blockShapes={blockShapes}
              zoom={zoom}
              isSel={isSel}
              onSelect={editable ? setSelection : undefined}
              onPost={(b, row, post, empty) => {
                if (quickPlant && empty) void plantAt(b.block.blockId, row, post);
                else if (editable) setSelection({ kind: 'post', blockId: b.block.blockId, rowId: row.rowId, post });
              }}
            />
            <DrawLayer mode={drawing} onComplete={onDrawn} />
          </MapContainer>
          {noGeometry && !drawing && (
            <div className="map-empty">{editable ? 'Nothing on the map yet: start with "Draw farm outline".' : 'Nothing drawn on the map yet.'}</div>
          )}
          {!noGeometry && hasRowLines && !showPosts && !drawing && (
            <button type="button" className="map-hint map-hint-btn" onClick={() => map?.setZoom(POSTS_ZOOM, { animate: true })}>
              <ZoomIn size={14} /> Zoom in to see posts and plants
            </button>
          )}
          {busy && <div className="map-hint">Saving…</div>}
        </div>

        {editable && (
          <aside className="map-panel" ref={panelRef}>
            {!selection && <MapLegend />}
            {selection?.kind === 'farm' && (
              <Card>
                <div className="card-head">
                  <strong>{d.farm.farmName}</strong>
                  <Badge tone="primary">Farm</Badge>
                </div>
                <DetailList
                  rows={
                    [
                      ['Area', farmShape.length >= 3 ? formatArea(areaM2(farmShape)) : 'Not drawn'],
                      ['Blocks', String(d.blocks.length)],
                      ['Rows', String(d.blocks.reduce((n, b) => n + b.rows.length, 0))],
                      ['Plants', String(d.blocks.reduce((n, b) => n + b.plants.length, 0))],
                    ] as [string, string][]
                  }
                />
                <div className="panel-actions">
                  <Button variant="outline" icon={<Pencil size={16} />} onClick={() => setTool({ kind: 'farm-outline' })}>
                    Redraw outline
                  </Button>
                  <Button variant="text" icon={<ExternalLink size={16} />} onClick={() => navigate(`/farms/${farmId}/edit`)}>
                    Edit details
                  </Button>
                  {d.farm.boundary && (
                    <Button
                      variant="text"
                      icon={<Eraser size={16} />}
                      onClick={async () => {
                        if (await confirm({ title: 'Remove the farm outline?', message: 'Only the outline is removed; nothing else changes.', confirmLabel: 'Remove' }))
                          void run(() => farmsApi.update(farmId, { ...farmInput(d.farm), boundary: null }), 'Outline removed');
                      }}
                    >
                      Remove outline
                    </Button>
                  )}
                </div>
              </Card>
            )}

            {selection?.kind === 'block' && selBlock && (
              <Card>
                <div className="card-head">
                  <strong>{selBlock.block.blockName}</strong>
                  <Badge tone="accent">Block</Badge>
                </div>
                <DetailList
                  rows={(
                    [
                      ['Area', selBlock.block.area !== null ? formatArea(selBlock.block.area) : null],
                      ['Rows', String(selBlock.rows.length)],
                      ['Plants', String(selBlock.plants.length)],
                      ['Growing', selBlock.block.growingSystem],
                      ['Irrigation', selBlock.block.irrigationSystem],
                    ] as [string, string | null][]
                  ).filter((x): x is [string, string] => !!x[1])}
                />
                <div className="panel-actions">
                  <Button variant="outline" icon={<Rows3 size={16} />} onClick={() => setTool({ kind: 'new-row', blockId: selBlock.block.blockId })}>
                    Draw a row here
                  </Button>
                  <Button variant="outline" icon={<Pencil size={16} />} onClick={() => setTool({ kind: 'block-outline', blockId: selBlock.block.blockId })}>
                    {selBlock.block.boundary ? 'Redraw outline' : 'Draw outline'}
                  </Button>
                  <Button variant="text" icon={<ExternalLink size={16} />} onClick={() => navigate(`/farms/${farmId}/blocks/${selBlock.block.blockId}`)}>
                    Open block
                  </Button>
                  {selBlock.block.boundary && (
                    <Button
                      variant="text"
                      icon={<Eraser size={16} />}
                      onClick={async () => {
                        if (await confirm({ title: 'Remove the block outline?', message: 'Only the outline is removed; rows and plants stay.', confirmLabel: 'Remove' }))
                          void run(() => blocksApi.update(farmId, selBlock.block.blockId, { ...blockInput(selBlock.block), boundary: null }), 'Outline removed');
                      }}
                    >
                      Remove outline
                    </Button>
                  )}
                </div>
              </Card>
            )}

            {selection?.kind === 'row' && selBlock && selRow && (
              <RowPanel
                farmId={farmId}
                data={selBlock}
                row={selRow}
                onShowPosts={() => zoomToRow(selRow)}
                onFirstPost={() => {
                  zoomToRow(selRow);
                  setSelection({ kind: 'post', blockId: selBlock.block.blockId, rowId: selRow.rowId, post: 1 });
                }}
                onRedraw={() => setTool({ kind: 'row-line', blockId: selBlock.block.blockId, rowId: selRow.rowId })}
                onSaved={() => void data.reload()}
                onRemoveLine={async () => {
                  if (await confirm({ title: `Remove ${selRow.rowLabel}'s line?`, message: 'The row and its plants stay; it just won’t be drawn on the map.', confirmLabel: 'Remove' }))
                    void run(
                      () =>
                        rowsApi.update(farmId, selBlock.block.blockId, selRow.rowId, {
                          ...rowInput(selRow),
                          startLatitude: null,
                          startLongitude: null,
                          endLatitude: null,
                          endLongitude: null,
                        }),
                      'Row line removed',
                    );
                }}
              />
            )}

            {selection?.kind === 'post' && selBlock && selRow && (
              <PostPanel
                farmId={farmId}
                data={selBlock}
                row={selRow}
                post={selection.post}
                onMove={(post) => {
                  setSelection({ ...selection, post });
                  const at = rowPosts(selRow, selBlock.plants).find((p) => p.post === post)?.at;
                  if (map && at && !map.getBounds().pad(-0.1).contains(at)) map.panTo(at);
                }}
                onBackToRow={() => setSelection({ kind: 'row', blockId: selBlock.block.blockId, rowId: selRow.rowId })}
                onChanged={() => void data.reload()}
              />
            )}
          </aside>
        )}
      </div>

      {pendingBlock && (
        <NewBlockModal
          farmId={farmId}
          points={pendingBlock}
          onClose={() => setPendingBlock(null)}
          onSaved={(block) => {
            setPendingBlock(null);
            setSelection({ kind: 'block', blockId: block.blockId });
            void data.reload();
          }}
        />
      )}
      {pendingRow && (
        <NewRowFlow
          farmId={farmId}
          blocks={d.blocks}
          pending={pendingRow}
          onClose={() => setPendingRow(null)}
          onSaved={() => {
            setPendingRow(null);
            void data.reload();
          }}
        />
      )}
    </div>
  );
}

/** All the farm's shapes. Separate so it can be remounted to switch taps on and off. */
function MapShapes({
  data,
  interactive,
  farmShape,
  blockShapes,
  zoom,
  isSel,
  onSelect,
  onPost,
}: {
  data: FarmMapData;
  interactive: boolean;
  farmShape: LatLng[];
  blockShapes: Map<number, LatLng[]>;
  zoom: number;
  isSel: (s: Selection) => boolean;
  onSelect?: (s: Selection) => void;
  onPost: (b: BlockData, row: BlockRow, post: number, empty: boolean) => void;
}) {
  const click = (s: Selection) => (onSelect ? { click: () => onSelect(s) } : undefined);
  const { farm } = data;
  const showPosts = zoom >= POSTS_ZOOM;
  const showLabels = zoom >= LABELS_ZOOM;
  const postRadius = zoom >= 21 ? 10 : zoom >= LABELS_ZOOM ? 8 : 6;

  return (
    <>
      {farmShape.length >= 3 ? (
        <Polygon
          positions={farmShape}
          interactive={interactive}
          eventHandlers={click({ kind: 'farm' })}
          pathOptions={{ color: isSel({ kind: 'farm' }) ? COLORS.selected : COLORS.farm, weight: 3, fillOpacity: 0.06 }}
        >
          <Tooltip sticky>{farm.farmName}</Tooltip>
        </Polygon>
      ) : (
        farm.latitude !== null &&
        farm.longitude !== null && (
          <Marker position={[farm.latitude, farm.longitude]} icon={pin('farm')} interactive={interactive} eventHandlers={click({ kind: 'farm' })}>
            <Tooltip>{farm.farmName}</Tooltip>
          </Marker>
        )
      )}

      {data.blocks.map((b) => {
        const shape = blockShapes.get(b.block.blockId) ?? [];
        const sel: Selection = { kind: 'block', blockId: b.block.blockId };
        return (
          <Fragment key={b.block.blockId}>
            {shape.length >= 3 ? (
              <Polygon
                positions={shape}
                interactive={interactive}
                eventHandlers={click(sel)}
                pathOptions={{ color: isSel(sel) ? COLORS.selected : COLORS.block, weight: 2, fillOpacity: showPosts ? 0.05 : 0.14 }}
              >
                {!showPosts && (
                  <Tooltip permanent direction="center" className="map-label">
                    {b.block.blockName}
                  </Tooltip>
                )}
              </Polygon>
            ) : (
              b.block.latitude !== null &&
              b.block.longitude !== null && (
                <Marker position={[b.block.latitude, b.block.longitude]} icon={pin('block')} interactive={interactive} eventHandlers={click(sel)}>
                  <Tooltip>{b.block.blockName}</Tooltip>
                </Marker>
              )
            )}

            {b.rows.map((r) => {
              const line = rowLine(r);
              if (!line) return null;
              const pest = b.pests.find((p) => p.rowId === r.rowId);
              const rowSel: Selection = { kind: 'row', blockId: b.block.blockId, rowId: r.rowId };
              const selected = isSel(rowSel);
              const color = selected ? COLORS.selected : pest ? COLORS[severityTone(pest.severity) as 'error' | 'warning' | 'info'] : COLORS.row;
              return (
                <Polyline
                  key={r.rowId}
                  positions={line}
                  interactive={interactive}
                  eventHandlers={click(rowSel)}
                  pathOptions={{
                    color,
                    weight: showPosts ? 3 : selected ? 8 : 6,
                    opacity: showPosts ? 0.7 : 1,
                    dashArray: r.supportType === 'Trellis' ? '12 8' : undefined,
                    lineCap: 'round',
                  }}
                >
                  <Tooltip sticky>
                    {joinParts([r.rowLabel, supportTypeLabel(r.supportType), r.lengthM !== null && `${r.lengthM} m`, pest && `${pest.pestName}: ${pest.severity}`])}
                  </Tooltip>
                </Polyline>
              );
            })}

            {showPosts &&
              b.rows.flatMap((r) =>
                rowPosts(r, b.plants).map(({ post, at, plants }) => {
                  const plant = plants[0];
                  const pest = plant ? latestPestFor(b, plant.plantId) : undefined;
                  const active = plants.some((p) => p.status === 'Active');
                  const selected = isSel({ kind: 'post', blockId: b.block.blockId, rowId: r.rowId, post });
                  return (
                    <CircleMarker
                      key={`${r.rowId}-${post}`}
                      center={at}
                      radius={selected ? postRadius + 3 : postRadius}
                      interactive={interactive}
                      bubblingMouseEvents={false}
                      eventHandlers={{ click: () => onPost(b, r, post, plants.length === 0) }}
                      pathOptions={{
                        color: selected ? COLORS.selected : pest ? COLORS[severityTone(pest.severity) as 'error' | 'warning' | 'info'] : plants.length ? '#ffffff' : '#6b7280',
                        weight: selected || pest ? 3 : 2,
                        fillColor: !plants.length ? '#ffffff' : active ? COLORS.farm : '#9ca3af',
                        fillOpacity: 1,
                      }}
                    >
                      <Tooltip direction="top" offset={[0, -postRadius]} permanent={showLabels} className="post-label">
                        {showLabels ? String(post) : joinParts([plantName(r, post), plants.length ? (active ? 'planted' : plant.status) : 'empty', pest && `${pest.pestName}: ${pest.severity}`])}
                      </Tooltip>
                    </CircleMarker>
                  );
                }),
              )}
          </Fragment>
        );
      })}
    </>
  );
}

function MapLegend() {
  return (
    <Card>
      <strong>How to use the map</strong>
      <ol className="howto-list">
        <li>
          <b>Draw farm outline</b>, then <b>Draw block</b>: trace around them with a finger or the mouse.
        </li>
        <li>
          <b>Draw row</b>: drag from post 1 to the far end, then say how many posts it has.
        </li>
        <li>
          Zoom in to see every post. <b>Tap a post</b> to add a plant, record a pest or add an observation.
        </li>
        <li>
          Planting a whole row? Turn on <b>Quick plant</b> and tap the empty posts.
        </li>
      </ol>
      <ul className="legend-list">
        <li>
          <i className="post empty" /> Empty post
        </li>
        <li>
          <i className="post planted" /> Planted post
        </li>
        <li>
          <i className="post removed" /> Plant removed / not active
        </li>
        <li>
          <i className="post ring" style={{ borderColor: COLORS.warning }} /> Pest on that plant (ring colour = level)
        </li>
        <li>
          <i className="line" style={{ background: COLORS.row }} /> Row &nbsp;
          <i className="line dashed" style={{ color: COLORS.row }} /> Trellis row
        </li>
        <li>
          <i className="line" style={{ background: COLORS.info }} />
          <i className="line" style={{ background: COLORS.warning }} />
          <i className="line" style={{ background: COLORS.error }} /> Latest pest in the row: Present, Concern, Infestation
        </li>
      </ul>
    </Card>
  );
}

function RowPanel({
  farmId,
  data,
  row,
  onShowPosts,
  onFirstPost,
  onRedraw,
  onRemoveLine,
  onSaved,
}: {
  farmId: number;
  data: BlockData;
  row: BlockRow;
  onShowPosts: () => void;
  onFirstPost: () => void;
  onRedraw: () => void;
  onRemoveLine: () => void;
  onSaved: () => void;
}) {
  const navigate = useNavigate();
  const { toast } = useFeedback();
  const [editing, setEditing] = useState(false);
  const [count, setCount] = useState('');
  const [saving, setSaving] = useState(false);
  const posts = rowPosts(row, data.plants);
  const planted = posts.filter((p) => p.plants.length).length;
  const length = rowLength(row);
  const latest = data.pests.find((p) => p.rowId === row.rowId);
  const needsPosts = !!rowLine(row) && !row.postSpacingM;

  async function savePostCount(e: FormEvent) {
    e.preventDefault();
    const n = Number(count);
    if (!Number.isInteger(n) || n < 2 || !length) return;
    setSaving(true);
    try {
      await rowsApi.update(farmId, data.block.blockId, row.rowId, { ...rowInput(row), postSpacingM: spacingForCount(length, n) });
      toast(`${row.rowLabel}: ${n} posts`);
      setCount('');
      onSaved();
    } catch (err) {
      toast(err instanceof ApiError ? err.message : 'Could not save.', 'error');
    } finally {
      setSaving(false);
    }
  }

  return (
    <Card>
      <div className="card-head">
        <strong>{row.rowLabel}</strong>
        <Badge tone={row.supportType === 'Trellis' ? 'info' : 'success'}>{supportTypeLabel(row.supportType)}</Badge>
      </div>
      <p className="muted small">{data.block.blockName}</p>

      {posts.length > 0 && (
        <div className="row-progress">
          <div className="row-progress-bar">
            <div style={{ width: `${(planted / posts.length) * 100}%` }} />
          </div>
          <span className="small">
            <b>{planted}</b> of {posts.length} posts planted
          </span>
        </div>
      )}

      <DetailList
        rows={(
          [
            ['Length', row.lengthM !== null && `${row.lengthM} m`],
            ['Post spacing', row.postSpacingM !== null && `${row.postSpacingM} m`],
            ['Bearing', row.orientationDegrees !== null && `${row.orientationDegrees}°`],
            ['Latest pest', latest && `${latest.pestName} (${latest.severity}), ${formatDate(latest.observationDate)}`],
          ] as [string, string | false | undefined][]
        ).filter((x): x is [string, string] => !!x[1])}
      />

      {rowLine(row) && (
        <form className={`post-count${needsPosts ? ' highlight' : ''}`} onSubmit={savePostCount}>
          <label htmlFor="post-count">{needsPosts ? 'How many posts in this row?' : 'Change number of posts'}</label>
          <div className="post-count-row">
            <input
              id="post-count"
              inputMode="numeric"
              placeholder={posts.length ? String(posts.length) : 'e.g. 30'}
              value={count}
              onChange={(e) => setCount(e.target.value.replace(/\D/g, ''))}
            />
            <Button type="submit" loading={saving} disabled={!count || Number(count) < 2 || !length}>
              Set
            </Button>
          </div>
          {count && Number(count) >= 2 && length && <span className="muted small">About {spacingForCount(length, Number(count))} m apart</span>}
        </form>
      )}

      <div className="panel-actions">
        {rowLine(row) && (
          <>
            <Button icon={<ZoomIn size={16} />} onClick={onShowPosts}>
              Show posts
            </Button>
            {posts.length > 0 && (
              <Button variant="outline" onClick={onFirstPost}>
                Start at post 1
              </Button>
            )}
          </>
        )}
        <Button variant="outline" icon={<Pencil size={16} />} onClick={() => setEditing(true)}>
          Edit row
        </Button>
        <Button variant="outline" icon={<Spline size={16} />} onClick={onRedraw}>
          Redraw line
        </Button>
        <Button variant="text" icon={<ExternalLink size={16} />} onClick={() => navigate(`/farms/${farmId}/blocks/${data.block.blockId}?tab=plants&rowId=${row.rowId}`)}>
          Plant list
        </Button>
        <Button variant="text" icon={<Eraser size={16} />} onClick={onRemoveLine}>
          Remove line
        </Button>
      </div>
      {editing && (
        <RowModal
          farmId={farmId}
          blockId={data.block.blockId}
          row={row}
          nextSortOrder={row.sortOrder}
          onClose={() => setEditing(false)}
          onSaved={() => {
            setEditing(false);
            onSaved();
          }}
        />
      )}
    </Card>
  );
}

/** One post: what's planted there, its latest pest and observation, and the jobs a farmer does at a post. */
function PostPanel({
  farmId,
  data,
  row,
  post,
  onMove,
  onBackToRow,
  onChanged,
}: {
  farmId: number;
  data: BlockData;
  row: BlockRow;
  post: number;
  onMove: (post: number) => void;
  onBackToRow: () => void;
  onChanged: () => void;
}) {
  const [modal, setModal] = useState<{ kind: 'plant' } | { kind: 'pest'; plantId: number | null } | { kind: 'obs'; plantId: number } | null>(null);
  const total = rowPosts(row, data.plants).length;
  const plants = data.plants.filter((p) => p.rowId === row.rowId && p.positionInRow === post);

  return (
    <Card className="post-panel">
      <div className="post-nav">
        <Button variant="outline" icon={<ChevronLeft size={18} />} disabled={post <= 1} onClick={() => onMove(post - 1)} aria-label="Previous post" />
        <div className="post-nav-title">
          <strong>Post {post}</strong>
          <button type="button" className="link-btn" onClick={onBackToRow}>
            {row.rowLabel}
            {total ? ` · ${total} posts` : ''}
          </button>
        </div>
        <Button variant="outline" icon={<ChevronRight size={18} />} disabled={post >= total} onClick={() => onMove(post + 1)} aria-label="Next post" />
      </div>

      {!plants.length ? (
        <div className="post-empty">
          <p className="muted">Nothing planted at this post yet.</p>
          <Button variant="accent" block icon={<Sprout size={18} />} onClick={() => setModal({ kind: 'plant' })}>
            Add plant here
          </Button>
        </div>
      ) : (
        plants.map((plant) => {
          const pest = latestPestFor(data, plant.plantId);
          const obs = latestObsFor(data, plant.plantId);
          return (
            <div key={plant.plantId} className="post-plant">
              <div className="card-head">
                <strong>{plant.source ? `${plant.source} plant` : `Plant #${plant.plantId}`}</strong>
                <Badge tone={plant.status === 'Active' ? 'success' : 'neutral'}>{plant.status}</Badge>
              </div>
              <DetailList
                rows={(
                  [
                    ['Planted', plant.plantingDate && formatDate(plant.plantingDate)],
                    [
                      'Latest pest',
                      pest && (
                        <>
                          <Badge tone={severityTone(pest.severity)}>{pest.severity}</Badge> {pest.pestName}, {formatDate(pest.observationDate)}
                          {pest.treatment && <span className="muted"> · treated: {pest.treatment}</span>}
                        </>
                      ),
                    ],
                    [
                      'Last checked',
                      obs &&
                        joinParts([
                          formatDate(obs.observationDate),
                          obs.stage !== null && STAGES[obs.stage],
                          obs.growth !== null && `growth ${GROWTH_LEVELS[obs.growth].toLowerCase()}`,
                          obs.flowerCount !== null && `${obs.flowerCount} flowers`,
                          obs.fruitCount !== null && `${obs.fruitCount} fruit`,
                        ]),
                    ],
                    ['Notes', plant.notes],
                  ] as [string, ReactNode][]
                ).filter((x) => !!x[1])}
              />
              <div className="post-actions">
                <Button variant="outline" onClick={() => setModal({ kind: 'obs', plantId: plant.plantId })}>
                  Add observation
                </Button>
                <Button variant="outline" onClick={() => setModal({ kind: 'pest', plantId: plant.plantId })}>
                  Record pest
                </Button>
              </div>
            </div>
          );
        })
      )}
      {plants.length > 0 && (
        <Button variant="text" icon={<Sprout size={16} />} onClick={() => setModal({ kind: 'plant' })}>
          Add another plant at this post
        </Button>
      )}

      {modal?.kind === 'plant' && (
        <AddPlantHereModal
          farmId={farmId}
          blockId={data.block.blockId}
          row={row}
          post={post}
          onClose={() => setModal(null)}
          onSaved={() => {
            setModal(null);
            onChanged();
          }}
        />
      )}
      {modal?.kind === 'pest' && (
        <PestModal
          farmId={farmId}
          blockId={data.block.blockId}
          rows={data.rows}
          plants={data.plants}
          record={null}
          defaults={{ rowId: row.rowId, plantId: modal.plantId }}
          onClose={() => setModal(null)}
          onSaved={() => {
            setModal(null);
            onChanged();
          }}
        />
      )}
      {modal?.kind === 'obs' && (
        <AddObservationModal
          farmId={farmId}
          blockId={data.block.blockId}
          rows={data.rows}
          plants={data.plants}
          defaultPlantId={modal.plantId}
          onClose={() => setModal(null)}
          onSaved={() => {
            setModal(null);
            onChanged();
          }}
        />
      )}
    </Card>
  );
}

function AddPlantHereModal({
  farmId,
  blockId,
  row,
  post,
  onClose,
  onSaved,
}: {
  farmId: number;
  blockId: number;
  row: BlockRow;
  post: number;
  onClose: () => void;
  onSaved: () => void;
}) {
  const { toast } = useFeedback();
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const form = useForm({ plantingDate: today(), source: '', notes: '' }, () => ({ source: [v.maxLength(100, 'Source')] }));

  async function submit(e: FormEvent) {
    e.preventDefault();
    if (!form.validate()) return;
    setSaving(true);
    setError(null);
    try {
      await plantsApi.create(farmId, blockId, {
        rowId: row.rowId,
        positionInRow: post,
        plantingDate: form.values.plantingDate || null,
        status: 'Active',
        source: textOrNull(form.values.source),
        notes: textOrNull(form.values.notes),
        varietyId: null,
      });
      toast(`Planted ${plantName(row, post)}`);
      onSaved();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Could not add the plant.');
      setSaving(false);
    }
  }

  return (
    <Modal
      title={`Plant at ${plantName(row, post)}`}
      onClose={onClose}
      footer={
        <>
          <Button variant="text" onClick={onClose}>
            Cancel
          </Button>
          <Button type="submit" form="plant-here-form" loading={saving}>
            Add plant
          </Button>
        </>
      }
    >
      <form id="plant-here-form" onSubmit={submit} noValidate>
        <ErrorBanner message={error} />
        <TextField label="Planting date" type="date" {...form.field('plantingDate')} />
        <TextField label="Source (optional)" maxLength={100} hint="Where the cutting came from, e.g. Lees, Karon" {...form.field('source')} />
        <TextField label="Notes (optional)" {...form.field('notes')} />
      </form>
    </Modal>
  );
}

function NewBlockModal({ farmId, points, onClose, onSaved }: { farmId: number; points: LatLng[]; onClose: () => void; onSaved: (block: FarmBlock) => void }) {
  const { toast } = useFeedback();
  const area = Math.round(areaM2(points) * 100) / 100;
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const form = useForm({ blockName: '', growingSystem: '' }, () => ({
    blockName: [v.required('Enter a block name'), v.maxLength(100, 'Block name')],
    growingSystem: [v.maxLength(100, 'Growing system')],
  }));

  async function submit(e: FormEvent) {
    e.preventDefault();
    if (!form.validate()) return;
    setSaving(true);
    setError(null);
    const [lat, lng] = centroid(points);
    try {
      const block = await blocksApi.create(farmId, {
        blockName: form.values.blockName.trim(),
        growingSystem: textOrNull(form.values.growingSystem),
        area,
        latitude: lat,
        longitude: lng,
        boundary: latLngsToPolygon(points),
        trellisSystem: null,
        irrigationSystem: null,
        soilType: null,
        mulchingType: null,
        notes: null,
      });
      toast('Block added. Now draw its rows.');
      onSaved(block);
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Could not add the block.');
      setSaving(false);
    }
  }

  return (
    <Modal
      title="New block"
      onClose={onClose}
      footer={
        <>
          <Button variant="text" onClick={onClose}>
            Cancel
          </Button>
          <Button type="submit" form="map-block-form" loading={saving}>
            Add block
          </Button>
        </>
      }
    >
      <form id="map-block-form" onSubmit={submit} noValidate>
        <ErrorBanner message={error} />
        <p className="muted small">Drawn area: {formatArea(area)}</p>
        <TextField label="Block name" maxLength={100} {...form.field('blockName')} />
        <TextField label="Growing system" maxLength={100} hint="Open field, greenhouse, shade structure" {...form.field('growingSystem')} />
      </form>
    </Modal>
  );
}

/** A drawn row: pick the block if it couldn't be worked out, then fill in the row details (incl. number of posts). */
function NewRowFlow({
  farmId,
  blocks,
  pending,
  onClose,
  onSaved,
}: {
  farmId: number;
  blocks: BlockData[];
  pending: { line: [LatLng, LatLng]; blockId: number | null };
  onClose: () => void;
  onSaved: () => void;
}) {
  const [blockId, setBlockId] = useState<number | null>(pending.blockId);
  const [choice, setChoice] = useState('');

  if (blockId === null) {
    return (
      <Modal
        title="Which block is this row in?"
        onClose={onClose}
        footer={
          <>
            <Button variant="text" onClick={onClose}>
              Cancel
            </Button>
            <Button disabled={!choice} onClick={() => setBlockId(Number(choice))}>
              Next
            </Button>
          </>
        }
      >
        <SelectField label="Block" value={choice} onChange={(e) => setChoice(e.target.value)}>
          <option value="">Choose a block</option>
          {blocks.map((b) => (
            <option key={b.block.blockId} value={b.block.blockId}>
              {b.block.blockName}
            </option>
          ))}
        </SelectField>
        <p className="muted small">Tip: draw the block’s outline first and rows inside it are matched automatically.</p>
      </Modal>
    );
  }

  const rows = blocks.find((b) => b.block.blockId === blockId)?.rows ?? [];
  return (
    <RowModal
      farmId={farmId}
      blockId={blockId}
      row={null}
      line={pending.line}
      nextSortOrder={rows.reduce((max, r) => Math.max(max, r.sortOrder), 0) + 1}
      onClose={onClose}
      onSaved={onSaved}
    />
  );
}
