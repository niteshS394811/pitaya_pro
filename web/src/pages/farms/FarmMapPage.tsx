import { useParams } from 'react-router-dom';
import { farmsApi } from '../../api/endpoints';
import { Page } from '../../components/Layout';
import { useResource } from '../../lib/useResource';
import { FarmMap } from './FarmMap';

/** Full map editor: draw the farm, blocks and rows by hand and see plants and pests on them. */
export function FarmMapPage() {
  const farmId = Number(useParams().farmId);
  const farm = useResource(() => farmsApi.get(farmId), [farmId]);
  return (
    <Page title="Farm map" subtitle={farm.data?.farmName} backTo={`/farms/${farmId}`}>
      <FarmMap farmId={farmId} editable height={620} />
    </Page>
  );
}
