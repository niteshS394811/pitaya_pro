import { api } from './client';
import type {
  BlockRow,
  BlockRowInput,
  Farm,
  FarmBlock,
  FarmBlockInput,
  FarmInput,
  LoginResponse,
  PestObservation,
  PestObservationInput,
  Plant,
  PlantInput,
  PlantObservation,
  PlantObservationInput,
  TestRecord,
  TestRecordInput,
} from './types';

const farm = (farmId: number) => `/api/farms/${farmId}`;
const block = (farmId: number, blockId: number) => `${farm(farmId)}/blocks/${blockId}`;

export const authApi = {
  register: (body: { email: string; password: string; confirmPassword: string; firstName: string; lastName: string; phoneNumber?: string }) =>
    api.post('/api/auth/register', body, false),
  login: (email: string, password: string) => api.post<LoginResponse>('/api/auth/login', { email, password }, false),
  logout: (refreshToken: string) => api.post('/api/auth/logout', { refreshToken }, false),
  forgotPassword: (email: string) => api.post('/api/auth/forgot-password', { email }, false),
  resetPassword: (body: { email: string; code: string; newPassword: string; confirmNewPassword: string }) =>
    api.post('/api/auth/reset-password', body, false),
};

export const farmsApi = {
  list: () => api.get<Farm[]>('/api/farms'),
  get: (farmId: number) => api.get<Farm>(farm(farmId)),
  create: (body: FarmInput) => api.post<Farm>('/api/farms', body),
  update: (farmId: number, body: FarmInput) => api.put<Farm>(farm(farmId), body),
  remove: (farmId: number) => api.delete(farm(farmId)),
};

export const blocksApi = {
  list: (farmId: number) => api.get<FarmBlock[]>(`${farm(farmId)}/blocks`),
  get: (farmId: number, blockId: number) => api.get<FarmBlock>(block(farmId, blockId)),
  create: (farmId: number, body: FarmBlockInput) => api.post<FarmBlock>(`${farm(farmId)}/blocks`, body),
  update: (farmId: number, blockId: number, body: FarmBlockInput) => api.put<FarmBlock>(block(farmId, blockId), body),
  remove: (farmId: number, blockId: number) => api.delete(block(farmId, blockId)),
};

export const plantsApi = {
  list: (farmId: number, blockId: number, rowId?: number | null) =>
    api.get<Plant[]>(`${block(farmId, blockId)}/plants`, { rowId }),
  create: (farmId: number, blockId: number, body: PlantInput) => api.post<Plant>(`${block(farmId, blockId)}/plants`, body),
};

export const observationsApi = {
  list: (farmId: number, blockId: number) => api.get<PlantObservation[]>(`${block(farmId, blockId)}/observations`),
  create: (farmId: number, blockId: number, body: PlantObservationInput) =>
    api.post<PlantObservation>(`${block(farmId, blockId)}/observations`, body),
};

export const rowsApi = {
  list: (farmId: number, blockId: number) => api.get<BlockRow[]>(`${block(farmId, blockId)}/rows`),
  create: (farmId: number, blockId: number, body: BlockRowInput) => api.post<BlockRow>(`${block(farmId, blockId)}/rows`, body),
  update: (farmId: number, blockId: number, rowId: number, body: BlockRowInput) =>
    api.put<BlockRow>(`${block(farmId, blockId)}/rows/${rowId}`, body),
  remove: (farmId: number, blockId: number, rowId: number) => api.delete(`${block(farmId, blockId)}/rows/${rowId}`),
};

export const pestsApi = {
  list: (farmId: number, blockId: number, filters: { rowId?: number | null; severity?: string | null } = {}) =>
    api.get<PestObservation[]>(`${block(farmId, blockId)}/pest-observations`, filters),
  create: (farmId: number, blockId: number, body: PestObservationInput) =>
    api.post<PestObservation>(`${block(farmId, blockId)}/pest-observations`, body),
  update: (farmId: number, blockId: number, id: number, body: PestObservationInput) =>
    api.put<PestObservation>(`${block(farmId, blockId)}/pest-observations/${id}`, body),
  remove: (farmId: number, blockId: number, id: number) => api.delete(`${block(farmId, blockId)}/pest-observations/${id}`),
};

export const testsApi = {
  list: (farmId: number, filters: { testType?: string | null; blockId?: number | null; rowId?: number | null } = {}) =>
    api.get<TestRecord[]>(`${farm(farmId)}/tests`, filters),
  create: (farmId: number, body: TestRecordInput) => api.post<TestRecord>(`${farm(farmId)}/tests`, body),
  remove: (farmId: number, testId: number) => api.delete(`${farm(farmId)}/tests/${testId}`),
};
