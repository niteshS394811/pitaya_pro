import { ChevronRight, Plus, Tractor } from 'lucide-react';
import { useNavigate } from 'react-router-dom';
import { farmsApi } from '../../api/endpoints';
import { Page } from '../../components/Layout';
import { FarmsOverviewMap } from './FarmsOverviewMap';
import { Button, Card, EmptyState, ErrorState, Spinner } from '../../components/ui';
import { joinParts } from '../../lib/format';
import { useResource } from '../../lib/useResource';

export function FarmListPage() {
  const navigate = useNavigate();
  const farms = useResource(() => farmsApi.list(), []);

  return (
    <Page
      title="My Farms"
      fab={
        <Button variant="accent" className="fab" icon={<Plus size={20} />} onClick={() => navigate('/farms/new')}>
          Add farm
        </Button>
      }
    >
      {farms.loading && !farms.data ? (
        <Spinner />
      ) : farms.error ? (
        <ErrorState message={farms.error.message} onRetry={farms.reload} />
      ) : !farms.data?.length ? (
        <>
          <FarmsOverviewMap farms={[]} onCreated={farms.reload} />
          <EmptyState icon={<Tractor size={56} />} title="No farms yet" message='Draw your farm on the map above, or click "Add farm".' />
        </>
      ) : (
        <>
          <FarmsOverviewMap farms={farms.data} onCreated={farms.reload} />
          <div className="list">
          {farms.data.map((farm) => (
            <Card key={farm.farmId} onClick={() => navigate(`/farms/${farm.farmId}`)}>
              <div className="list-tile">
                <div className="avatar">
                  <Tractor size={22} />
                </div>
                <div className="tile-text">
                  <strong>{farm.farmName}</strong>
                  <span className="muted">
                    {joinParts([farm.region, farm.climateZone]) || farm.address || 'No location set'}
                  </span>
                </div>
                <ChevronRight className="muted-icon" size={20} />
              </div>
            </Card>
          ))}
          </div>
        </>
      )}
    </Page>
  );
}
