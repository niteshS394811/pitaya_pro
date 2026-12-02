import { Plus, X } from 'lucide-react';
import { useState, type FormEvent } from 'react';
import { ApiError } from '../../api/client';
import { testsApi } from '../../api/endpoints';
import { TEST_TYPES, type TestType } from '../../api/types';
import { Button, ChipGroup, ErrorBanner, IconButton, Modal, SelectField, TextArea, TextField, useFeedback } from '../../components/ui';
import { today } from '../../lib/format';
import { textOrNull } from '../../lib/validators';
import type { FarmLayout } from './TestsPage';

interface ResultRow {
  key: number;
  analyteCode: string;
  value: string;
  unit: string;
  rangeMin: string;
  rangeMax: string;
}

let nextKey = 1;
const row = (analyteCode = '', unit = ''): ResultRow => ({ key: nextKey++, analyteCode, value: '', unit, rangeMin: '', rangeMax: '' });

// The client: every result matters together, calcium and micronutrients included.
const LEAF_PANEL: [string, string][] = [
  ['N', '%'], ['P', '%'], ['K', '%'], ['S', '%'], ['Ca', '%'], ['Mg', '%'], ['Na', '%'], ['Cl', '%'],
  ['Fe', 'mg/kg'], ['Mn', 'mg/kg'], ['Zn', 'mg/kg'], ['Cu', 'mg/kg'], ['B', 'mg/kg'], ['Mo', 'mg/kg'],
];

const presets: { label: string; type: TestType; rows: () => ResultRow[] }[] = [
  { label: 'pH check', type: 'SOIL', rows: () => [row('pH_water', 'pH')] },
  { label: 'Full leaf panel', type: 'LEAF', rows: () => LEAF_PANEL.map(([a, u]) => row(a, u)) },
];

export function AddTestModal({ farmId, layout, onClose, onSaved }: { farmId: number; layout: FarmLayout; onClose: () => void; onSaved: () => void }) {
  const { toast } = useFeedback();
  const [testType, setTestType] = useState<TestType>('SOIL');
  const [header, setHeader] = useState({
    blockId: layout.blocks.length === 1 ? String(layout.blocks[0].blockId) : '',
    rowId: '',
    sampleDate: today(),
    sampleLabel: '',
    labName: '',
    labFileNo: '',
    plantPart: '',
    cropStage: '',
    notes: '',
  });
  const [results, setResults] = useState<ResultRow[]>(presets[0].rows());
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [submitted, setSubmitted] = useState(false);

  const rows = header.blockId ? layout.rowsByBlock.get(Number(header.blockId)) ?? [] : [];
  const set = (key: keyof typeof header) => (e: { target: { value: string } }) => setHeader((h) => ({ ...h, [key]: e.target.value }));
  const updateResult = (key: number, field: keyof ResultRow, value: string) =>
    setResults((rs) => rs.map((r) => (r.key === key ? { ...r, [field]: value } : r)));

  // Blank value rows (e.g. untested elements from the leaf panel) are skipped, not sent.
  const filled = results.filter((r) => r.value.trim() !== '');
  const resultError = (r: ResultRow): string | null => {
    if (!r.value.trim()) return null;
    if (!r.analyteCode.trim()) return 'Analyte needed';
    if (!r.unit.trim()) return 'Unit needed';
    if (Number.isNaN(Number(r.value))) return 'Value must be a number';
    if ((r.rangeMin && Number.isNaN(Number(r.rangeMin))) || (r.rangeMax && Number.isNaN(Number(r.rangeMax)))) return 'Range must be numbers';
    if (r.rangeMin && r.rangeMax && Number(r.rangeMin) > Number(r.rangeMax)) return 'Min is above max';
    return null;
  };

  async function submit(e: FormEvent) {
    e.preventDefault();
    setSubmitted(true);
    if (!filled.length) {
      setError('Enter at least one result value.');
      return;
    }
    if (filled.some(resultError)) {
      setError('Fix the highlighted results.');
      return;
    }
    setSaving(true);
    setError(null);
    try {
      await testsApi.create(farmId, {
        testType,
        blockId: header.blockId ? Number(header.blockId) : null,
        rowId: header.rowId ? Number(header.rowId) : null,
        sampleDate: header.sampleDate || null,
        resultDate: null,
        sampleLabel: textOrNull(header.sampleLabel),
        labName: textOrNull(header.labName),
        labFileNo: textOrNull(header.labFileNo),
        plantPart: textOrNull(header.plantPart),
        cropStage: textOrNull(header.cropStage),
        notes: textOrNull(header.notes),
        results: filled.map((r) => ({
          analyteCode: r.analyteCode.trim(),
          value: Number(r.value),
          unit: r.unit.trim(),
          rangeMin: r.rangeMin.trim() ? Number(r.rangeMin) : null,
          rangeMax: r.rangeMax.trim() ? Number(r.rangeMax) : null,
        })),
      });
      toast('Test saved');
      onSaved();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Could not save the test.');
      setSaving(false);
    }
  }

  return (
    <Modal
      title="Add test"
      wide
      onClose={onClose}
      footer={
        <>
          <Button variant="text" onClick={onClose}>
            Cancel
          </Button>
          <Button type="submit" form="test-form" loading={saving}>
            Save test
          </Button>
        </>
      }
    >
      <form id="test-form" onSubmit={submit} noValidate>
        <ErrorBanner message={error} />
        <div className="chips quick-picks">
          <span className="muted small">Start from:</span>
          {presets.map((p) => (
            <button
              type="button"
              key={p.label}
              className="chip small"
              onClick={() => {
                setTestType(p.type);
                setResults(p.rows());
                if (p.type === 'LEAF') setHeader((h) => ({ ...h, plantPart: h.plantPart || 'Leaves' }));
              }}
            >
              {p.label}
            </button>
          ))}
        </div>
        <ChipGroup label="Type" options={TEST_TYPES} value={testType} onChange={setTestType} render={(t) => (t === 'LEAF' ? 'Leaf' : 'Soil')} />
        <div className="grid-3">
          <SelectField label="Block" value={header.blockId} onChange={(e) => setHeader((h) => ({ ...h, blockId: e.target.value, rowId: '' }))}>
            <option value="">Whole farm</option>
            {layout.blocks.map((b) => (
              <option key={b.blockId} value={b.blockId}>
                {b.blockName}
              </option>
            ))}
          </SelectField>
          <SelectField label="Row" value={header.rowId} onChange={set('rowId')} disabled={!rows.length}>
            <option value="">{rows.length ? 'Whole block' : 'No rows'}</option>
            {rows.map((r) => (
              <option key={r.rowId} value={r.rowId}>
                {r.rowLabel}
              </option>
            ))}
          </SelectField>
          <TextField label="Sample date" type="date" value={header.sampleDate} onChange={set('sampleDate')} />
        </div>
        {testType === 'LEAF' && (
          <div className="grid-3">
            <TextField label="Sample ID" maxLength={200} hint="As on the report, e.g. a variety" value={header.sampleLabel} onChange={set('sampleLabel')} />
            <TextField label="Lab" maxLength={200} value={header.labName} onChange={set('labName')} />
            <TextField label="Lab file no." maxLength={50} value={header.labFileNo} onChange={set('labFileNo')} />
            <TextField label="Plant part" maxLength={50} value={header.plantPart} onChange={set('plantPart')} />
            <TextField label="Crop stage" maxLength={50} hint="Vegetative, Flowering, Fruiting" value={header.cropStage} onChange={set('cropStage')} />
          </div>
        )}

        <div className="field">
          <span className="field-label">Results</span>
          <p className="muted small">Enter every result on the report. Rows left without a value are skipped.</p>
          <div className="result-grid">
            <div className="result-grid-head">
              <span>Analyte</span>
              <span>Value</span>
              <span>Unit</span>
              <span>Min</span>
              <span>Max</span>
              <span />
            </div>
            {results.map((r) => {
              const err = submitted ? resultError(r) : null;
              return (
                <div key={r.key} className={`result-grid-row${err ? ' has-error' : ''}`}>
                  <input aria-label="Analyte" placeholder="e.g. Ca" maxLength={20} value={r.analyteCode} onChange={(e) => updateResult(r.key, 'analyteCode', e.target.value)} />
                  <input aria-label="Value" inputMode="decimal" value={r.value} onChange={(e) => updateResult(r.key, 'value', e.target.value)} />
                  <input aria-label="Unit" placeholder="%" maxLength={15} value={r.unit} onChange={(e) => updateResult(r.key, 'unit', e.target.value)} />
                  <input aria-label="Range min" inputMode="decimal" value={r.rangeMin} onChange={(e) => updateResult(r.key, 'rangeMin', e.target.value)} />
                  <input aria-label="Range max" inputMode="decimal" value={r.rangeMax} onChange={(e) => updateResult(r.key, 'rangeMax', e.target.value)} />
                  <IconButton type="button" label="Remove result" onClick={() => setResults((rs) => rs.filter((x) => x.key !== r.key))}>
                    <X size={16} />
                  </IconButton>
                  {err && <span className="field-error result-error">{err}</span>}
                </div>
              );
            })}
          </div>
          <Button type="button" variant="text" icon={<Plus size={16} />} onClick={() => setResults((rs) => [...rs, row()])}>
            Add result
          </Button>
        </div>
        <TextArea label="Notes" value={header.notes} onChange={set('notes')} />
      </form>
    </Modal>
  );
}
