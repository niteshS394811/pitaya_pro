import { ChevronRight, FlaskConical, LayoutGrid, Map as MapIcon, Pencil, Plus, Trash2 } from 'lucide-react';
import { useNavigate, useParams } from 'react-router-dom';
import { ApiError } from '../../api/client';
import { blocksApi, farmsApi } from '../../api/endpoints';
import type { FarmBlock } from '../../api/types';
import { Page } from '../../components/Layout';
import { Button, Card, DetailList, EmptyState, ErrorState, IconButton, Spinner, useFeedback } from '../../components/ui';
import { joinParts } from '../../lib/format';
import { useResource } from '../../lib/useResource';
import { FarmMap } from './FarmMap';

export function FarmDetailPage() {
  const farmId = Number(useParams().farmId);
  const navigate = useNavigate();
  const { confirm, toast } = useFeedback();
  const farm = useResource(() => farmsApi.get(farmId), [farmId]);
  const blocks = useResource(() => blocksApi.list(farmId), [farmId]);

  async function deleteFarm() {
    const ok = await confirm({
      title: 'Delete farm?',
      message: 'This also deletes every block, plant and record under it. This cannot be undone.',
    });
    if (!ok) return;
    try {
      await farmsApi.remove(farmId);
      toast('Farm deleted');
      navigate('/farms');
    } catch (err) {
      toast(err instanceof ApiError ? err.message : 'Could not delete the farm.', 'error');
    }
  }

  async function deleteBlock(block: FarmBlock) {
    const ok = await confirm({ title: `Delete "${block.blockName}"?`, message: 'Its plants, rows and records go too. This cannot be undone.' });
    if (!ok) return;
    try {
      await blocksApi.remove(farmId, block.blockId);
      toast('Block deleted');
      await blocks.reload();
    } catch (err) {
      toast(err instanceof ApiError ? err.message : 'Could not delete the block.', 'error');
    }
  }

  const f = farm.data;
  const details: [string, string][] = f
    ? ([
        ['Address', f.address],
        ['Region', f.region],
        ['Climate zone', f.climateZone],
        ['Coordinates', f.latitude !== null && f.longitude !== null ? `${f.latitude}, ${f.longitude}` : null],
      ].filter(([, val]) => val) as [string, string][])
    : [];

  return (
    <Page
      title={f?.farmName ?? 'Farm'}
      backTo="/farms"
      actions={
        <>
          <IconButton label="Edit farm" tone="light" disabled={!f} onClick={() => navigate(`/farms/${farmId}/edit`)}>
            <Pencil size={20} />
          </IconButton>
          <IconButton label="Delete farm" tone="light" onClick={deleteFarm}>
            <Trash2 size={20} />
          </IconButton>
        </>
      }
      fab={
        <Button variant="accent" className="fab" icon={<Plus size={20} />} onClick={() => navigate(`/farms/${farmId}/blocks/new`)}>
          Add block
        </Button>
      }
    >
      {farm.loading && !f ? (
        <Spinner />
      ) : farm.error ? (
        <ErrorState message={farm.error.message} onRetry={farm.reload} />
      ) : (
        <>
          <div className="grid-summary">
            <Card>
              {details.length ? <DetailList rows={details} /> : <p className="muted">No additional details set.</p>}
            </Card>
            <Card className="link-card" onClick={() => navigate(`/farms/${farmId}/tests`)}>
              <div className="list-tile">
                <div className="avatar tone-info">
                  <FlaskConical size={22} />
                </div>
                <div className="tile-text">
                  <strong>Soil &amp; leaf tests</strong>
                  <span className="muted">Lab reports and row-by-row pH checks</span>
                </div>
                <ChevronRight className="muted-icon" size={20} />
              </div>
            </Card>
          </div>

          <div className="section-head">
            <h2 className="section-title">Map</h2>
            <Button variant="outline" icon={<MapIcon size={16} />} onClick={() => navigate(`/farms/${farmId}/map`)}>
              Open map editor
            </Button>
          </div>
          <FarmMap farmId={farmId} height={360} />

          <h2 className="section-title">Blocks</h2>
          {blocks.loading && !blocks.data ? (
            <Spinner />
          ) : blocks.error ? (
            <ErrorState message={blocks.error.message} onRetry={blocks.reload} />
          ) : !blocks.data?.length ? (
            <EmptyState icon={<LayoutGrid size={48} />} title="No blocks yet" message='Click "Add block" to create one.' />
          ) : (
            <div className="list">
              {blocks.data.map((block) => (
                <Card key={block.blockId} onClick={() => navigate(`/farms/${farmId}/blocks/${block.blockId}`)}>
                  <div className="list-tile">
                    <div className="avatar">
                      <LayoutGrid size={22} />
                    </div>
                    <div className="tile-text">
                      <strong>{block.blockName}</strong>
                      <span className="muted">
                        {joinParts([block.growingSystem, block.trellisSystem, block.area !== null && `${block.area} m²`]) ||
                          'No details set'}
                      </span>
                    </div>
                    <div className="tile-actions" onClick={(e) => e.stopPropagation()}>
                      <IconButton label="Edit block" onClick={() => navigate(`/farms/${farmId}/blocks/${block.blockId}/edit`)}>
                        <Pencil size={18} />
                      </IconButton>
                      <IconButton label="Delete block" tone="danger" onClick={() => deleteBlock(block)}>
                        <Trash2 size={18} />
                      </IconButton>
                    </div>
                    <ChevronRight className="muted-icon" size={20} />
                  </div>
                </Card>
              ))}
            </div>
          )}
        </>
      )}
    </Page>
  );
}
