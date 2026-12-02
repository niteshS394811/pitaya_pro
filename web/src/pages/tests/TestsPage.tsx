import { ChevronDown, ChevronUp, FlaskConical, Plus, Trash2 } from 'lucide-react';
import { useState } from 'react';
import { useParams } from 'react-router-dom';
import { ApiError } from '../../api/client';
import { blocksApi, farmsApi, rowsApi, testsApi } from '../../api/endpoints';
import type { BlockRow, FarmBlock, TestRecord } from '../../api/types';
import { Page } from '../../components/Layout';
import { Badge, Button, Card, EmptyState, ErrorState, IconButton, SelectField, Spinner, useFeedback } from '../../components/ui';
import { formatDate, joinParts } from '../../lib/format';
import { useResource } from '../../lib/useResource';
import { AddTestModal } from './AddTestModal';

export interface FarmLayout {
  blocks: FarmBlock[];
  rowsByBlock: Map<number, BlockRow[]>;
}

const statusTone = (s: string | null) => (s === 'Low' ? 'warning' : s === 'High' ? 'error' : s === 'OK' ? 'success' : 'neutral');

/** Blocks plus every block's rows, for the filters, the pH comparison and the add form. */
async function loadLayout(farmId: number): Promise<FarmLayout> {
  const blocks = await blocksApi.list(farmId);
  const rowLists = await Promise.all(blocks.map((b) => rowsApi.list(farmId, b.blockId).catch(() => [] as BlockRow[])));
  return { blocks, rowsByBlock: new Map(blocks.map((b, i) => [b.blockId, rowLists[i]])) };
}

export function TestsPage() {
  const farmId = Number(useParams().farmId);
  const { confirm, toast } = useFeedback();
  const [testType, setTestType] = useState('');
  const [blockId, setBlockId] = useState('');
  const [adding, setAdding] = useState(false);
  const [expanded, setExpanded] = useState<Set<number>>(new Set());

  const farm = useResource(() => farmsApi.get(farmId), [farmId]);
  const layout = useResource(() => loadLayout(farmId), [farmId]);
  const tests = useResource(
    () => testsApi.list(farmId, { testType: testType || null, blockId: blockId ? Number(blockId) : null }),
    [farmId, testType, blockId],
  );

  const blockName = (id: number | null) => layout.data?.blocks.find((b) => b.blockId === id)?.blockName;
  const rowLabel = (t: TestRecord) =>
    t.rowId && t.blockId ? layout.data?.rowsByBlock.get(t.blockId)?.find((r) => r.rowId === t.rowId)?.rowLabel : undefined;

  async function remove(t: TestRecord) {
    const ok = await confirm({ title: 'Delete this test?', message: 'The test and all its results are removed. This cannot be undone.' });
    if (!ok) return;
    try {
      await testsApi.remove(farmId, t.testId);
      toast('Test deleted');
      await tests.reload();
    } catch (err) {
      toast(err instanceof ApiError ? err.message : 'Could not delete the test.', 'error');
    }
  }

  const toggle = (id: number) =>
    setExpanded((prev) => {
      const next = new Set(prev);
      if (next.has(id)) next.delete(id);
      else next.add(id);
      return next;
    });

  return (
    <Page title="Soil & leaf tests" subtitle={farm.data?.farmName} backTo={`/farms/${farmId}`}>
      <div className="toolbar">
        <SelectField label="Type" value={testType} onChange={(e) => setTestType(e.target.value)}>
          <option value="">All tests</option>
          <option value="SOIL">Soil</option>
          <option value="LEAF">Leaf</option>
        </SelectField>
        <SelectField label="Block" value={blockId} onChange={(e) => setBlockId(e.target.value)}>
          <option value="">All blocks</option>
          {layout.data?.blocks.map((b) => (
            <option key={b.blockId} value={b.blockId}>
              {b.blockName}
            </option>
          ))}
        </SelectField>
        <div className="toolbar-spacer" />
        <Button variant="accent" icon={<Plus size={18} />} onClick={() => setAdding(true)} disabled={!layout.data}>
          Add test
        </Button>
      </div>

      {tests.loading && !tests.data ? (
        <Spinner />
      ) : tests.error ? (
        <ErrorState message={tests.error.message} onRetry={tests.reload} />
      ) : !tests.data?.length ? (
        <EmptyState
          icon={<FlaskConical size={48} />}
          title="No tests yet"
          message="Add a lab report (every result is kept) or a quick pH check for a row."
        />
      ) : (
        <>
          <PhByRow tests={tests.data} blockName={blockName} rowLabel={rowLabel} />
          <div className="list">
            {tests.data.map((t) => {
              const open = expanded.has(t.testId);
              const flagged = t.results.filter((r) => r.status === 'Low' || r.status === 'High').length;
              return (
                <Card key={t.testId}>
                  <div className="card-head">
                    <div>
                      <div className="badges">
                        <Badge tone={t.testType === 'LEAF' ? 'success' : 'accent'}>{t.testType === 'LEAF' ? 'Leaf' : 'Soil'}</Badge>
                        <strong>{t.sampleLabel || t.labName || (t.results.length === 1 ? t.results[0].analyteCode : 'Test')}</strong>
                      </div>
                      <p className="muted small">
                        {joinParts([
                          formatDate(t.sampleDate ?? t.resultDate),
                          blockName(t.blockId),
                          rowLabel(t),
                          t.labName,
                          `${t.results.length} result${t.results.length === 1 ? '' : 's'}`,
                        ])}
                      </p>
                    </div>
                    <div className="badges">
                      {flagged > 0 && <Badge tone="warning">{flagged} out of range</Badge>}
                      <IconButton label={open ? 'Hide results' : 'Show results'} onClick={() => toggle(t.testId)}>
                        {open ? <ChevronUp size={18} /> : <ChevronDown size={18} />}
                      </IconButton>
                      <IconButton label="Delete test" tone="danger" onClick={() => remove(t)}>
                        <Trash2 size={18} />
                      </IconButton>
                    </div>
                  </div>
                  {open && (
                    <div className="table-wrap">
                      <table className="results">
                        <thead>
                          <tr>
                            <th>Analyte</th>
                            <th className="num">Value</th>
                            <th>Unit</th>
                            <th className="num">Range</th>
                            <th>Status</th>
                          </tr>
                        </thead>
                        <tbody>
                          {t.results.map((r) => (
                            <tr key={r.resultId}>
                              <td>{r.analyteCode}</td>
                              <td className="num">{r.value}</td>
                              <td>{r.unit}</td>
                              <td className="num muted">
                                {r.rangeMin === null && r.rangeMax === null ? '–' : `${r.rangeMin ?? '…'} – ${r.rangeMax ?? '…'}`}
                              </td>
                              <td>{r.status ? <Badge tone={statusTone(r.status)}>{r.status}</Badge> : <span className="muted">–</span>}</td>
                            </tr>
                          ))}
                        </tbody>
                      </table>
                      {t.notes && <p className="small italic">{t.notes}</p>}
                    </div>
                  )}
                </Card>
              );
            })}
          </div>
        </>
      )}

      {adding && layout.data && (
        <AddTestModal
          farmId={farmId}
          layout={layout.data}
          onClose={() => setAdding(false)}
          onSaved={() => {
            setAdding(false);
            void tests.reload();
          }}
        />
      )}
    </Page>
  );
}

/** Latest pH per row, so variance between rows is visible at a glance (the client's reason for testing by row). */
function PhByRow({
  tests,
  blockName,
  rowLabel,
}: {
  tests: TestRecord[];
  blockName: (id: number | null) => string | undefined;
  rowLabel: (t: TestRecord) => string | undefined;
}) {
  const latest = new Map<number, { test: TestRecord; value: number }>();
  for (const t of tests) {
    if (!t.rowId) continue;
    const ph = t.results.find((r) => r.analyteCode.toLowerCase() === 'ph_water') ?? t.results.find((r) => r.analyteCode.toLowerCase().startsWith('ph'));
    if (!ph) continue;
    const current = latest.get(t.rowId);
    if (!current || (t.sampleDate ?? '') > (current.test.sampleDate ?? '')) latest.set(t.rowId, { test: t, value: ph.value });
  }
  const entries = [...latest.values()].sort((a, b) => a.value - b.value);
  if (entries.length < 2) return null;

  const min = entries[0].value;
  const max = entries[entries.length - 1].value;
  const scaleMin = Math.min(4, Math.floor(min));
  const scaleMax = Math.max(9, Math.ceil(max));

  return (
    <Card className="ph-card">
      <div className="card-head">
        <strong>pH by row</strong>
        <Badge tone={max - min >= 0.5 ? 'warning' : 'success'}>Spread {(max - min).toFixed(1)}</Badge>
      </div>
      <div className="ph-rows">
        {entries.map(({ test, value }) => (
          <div className="ph-row" key={test.rowId}>
            <span className="ph-label">{joinParts([blockName(test.blockId), rowLabel(test)], ' · ')}</span>
            <div className="ph-track">
              <div className="ph-fill" style={{ width: `${((value - scaleMin) / (scaleMax - scaleMin)) * 100}%` }} />
            </div>
            <span className="ph-value">{value}</span>
            <span className="muted small ph-date">{formatDate(test.sampleDate)}</span>
          </div>
        ))}
      </div>
    </Card>
  );
}
