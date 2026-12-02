import { Navigate, Outlet, Route, Routes } from 'react-router-dom';
import { useAuth } from './auth/AuthContext';
import { Spinner } from './components/ui';
import { ForgotPasswordPage } from './pages/auth/ForgotPasswordPage';
import { LoginPage } from './pages/auth/LoginPage';
import { RegisterPage } from './pages/auth/RegisterPage';
import { ResetPasswordPage } from './pages/auth/ResetPasswordPage';
import { BlockDetailPage } from './pages/blocks/BlockDetailPage';
import { BlockFormPage } from './pages/farms/BlockFormPage';
import { FarmDetailPage } from './pages/farms/FarmDetailPage';
import { FarmFormPage } from './pages/farms/FarmFormPage';
import { FarmListPage } from './pages/farms/FarmListPage';
import { FarmMapPage } from './pages/farms/FarmMapPage';
import { TestsPage } from './pages/tests/TestsPage';

/** Same redirects as the mobile go_router: signed-out users go to /login, signed-in users skip the auth screens. */
function RequireAuth() {
  const { status } = useAuth();
  if (status === 'unknown') return <Spinner label="Starting" />;
  return status === 'authenticated' ? <Outlet /> : <Navigate to="/login" replace />;
}

function GuestOnly() {
  const { status } = useAuth();
  if (status === 'unknown') return <Spinner label="Starting" />;
  return status === 'authenticated' ? <Navigate to="/farms" replace /> : <Outlet />;
}

export function App() {
  return (
    <Routes>
      <Route element={<GuestOnly />}>
        <Route path="/login" element={<LoginPage />} />
        <Route path="/register" element={<RegisterPage />} />
        <Route path="/forgot-password" element={<ForgotPasswordPage />} />
        <Route path="/reset-password" element={<ResetPasswordPage />} />
      </Route>
      <Route element={<RequireAuth />}>
        <Route path="/farms" element={<FarmListPage />} />
        <Route path="/farms/new" element={<FarmFormPage />} />
        <Route path="/farms/:farmId" element={<FarmDetailPage />} />
        <Route path="/farms/:farmId/edit" element={<FarmFormPage />} />
        <Route path="/farms/:farmId/tests" element={<TestsPage />} />
        <Route path="/farms/:farmId/map" element={<FarmMapPage />} />
        <Route path="/farms/:farmId/blocks/new" element={<BlockFormPage />} />
        <Route path="/farms/:farmId/blocks/:blockId" element={<BlockDetailPage />} />
        <Route path="/farms/:farmId/blocks/:blockId/edit" element={<BlockFormPage />} />
      </Route>
      <Route path="*" element={<Navigate to="/farms" replace />} />
    </Routes>
  );
}
