import { BarChart3, Bug, Map as MapIcon, Pencil, Rows3, Sprout } from 'lucide-react';
import type { ReactNode } from 'react';
import { useNavigate, useParams, useSearchParams } from 'react-router-dom';
import { blocksApi, rowsApi } from '../../api/endpoints';
import { Page } from '../../components/Layout';
import { ErrorState, IconButton, Spinner } from '../../components/ui';
import { joinParts } from '../../lib/format';
import { useResource } from '../../lib/useResource';
import type { BlockTabProps } from './blockShared';
import { ObservationsTab } from './ObservationsTab';
import { PestsTab } from './PestsTab';
import { PlantsTab } from './PlantsTab';
import { RowsTab } from './RowsTab';

const tabs: { key: string; label: string; icon: ReactNode }[] = [
  { key: 'plants', label: 'Plants', icon: <Sprout size={18} /> },
  { key: 'rows', label: 'Rows & posts', icon: <Rows3 size={18} /> },
  { key: 'observations', label: 'Observations', icon: <BarChart3 size={18} /> },
  { key: 'pests', label: 'Pests & disease', icon: <Bug size={18} /> },
];

export function BlockDetailPage() {
  const params = useParams();
  const farmId = Number(params.farmId);
  const blockId = Number(params.blockId);
  const navigate = useNavigate();
  const [search, setSearch] = useSearchParams();
  const active = tabs.some((t) => t.key === search.get('tab')) ? search.get('tab')! : 'plants';

  const block = useResource(() => blocksApi.get(farmId, blockId), [farmId, blockId]);
  // Rows feed every tab (plant positions, pest locations), so they're loaded once here.
  const rows = useResource(() => rowsApi.list(farmId, blockId), [farmId, blockId]);

  const b = block.data;
  const tabProps: BlockTabProps = {
    farmId,
    blockId,
    rows: rows.data ?? [],
    rowsUnavailable: !!rows.error,
    reloadRows: rows.reload,
  };

  return (
    <Page
      title={b?.blockName ?? 'Block'}
      subtitle={b ? joinParts([b.growingSystem, b.trellisSystem, b.irrigationSystem, b.area !== null && `${b.area} m²`]) : undefined}
      backTo={`/farms/${farmId}`}
      actions={
        <>
        <IconButton label="Farm map" tone="light" onClick={() => navigate(`/farms/${farmId}/map`)}>
          <MapIcon size={20} />
        </IconButton>
        <IconButton label="Edit block" tone="light" disabled={!b} onClick={() => navigate(`/farms/${farmId}/blocks/${blockId}/edit`)}>
          <Pencil size={20} />
        </IconButton>
        </>
      }
    >
      {block.loading && !b ? (
        <Spinner />
      ) : block.error ? (
        <ErrorState message={block.error.message} onRetry={block.reload} />
      ) : (
        <>
          <nav className="tabs" role="tablist">
            {tabs.map((t) => (
              <button
                key={t.key}
                role="tab"
                aria-selected={active === t.key}
                className={`tab${active === t.key ? ' active' : ''}`}
                onClick={() => setSearch({ tab: t.key }, { replace: true })}
              >
                {t.icon}
                <span>{t.label}</span>
              </button>
            ))}
          </nav>
          {rows.loading && !rows.data && !rows.error ? (
            <Spinner />
          ) : (
            <>
              {active === 'plants' && <PlantsTab {...tabProps} />}
              {active === 'rows' && <RowsTab {...tabProps} rowsError={rows.error?.message} />}
              {active === 'observations' && <ObservationsTab {...tabProps} />}
              {active === 'pests' && <PestsTab {...tabProps} />}
            </>
          )}
        </>
      )}
    </Page>
  );
}
