import { Routes, Route, Navigate } from 'react-router-dom';
import { AdminShell } from './layout/AdminShell';
import { RequireAuth } from './layout/RequireAuth';
import { LoginPage } from './pages/LoginPage';
import { MissionControlPage } from './pages/MissionControlPage';
import { AppDetailPage } from './pages/AppDetailPage';
import { SettingsPage } from './pages/SettingsPage';

export default function App() {
  return (
    <Routes>
      <Route path="/login" element={<LoginPage />} />
      <Route
        element={
          <RequireAuth>
            <AdminShell />
          </RequireAuth>
        }
      >
        <Route index element={<MissionControlPage />} />
        <Route path="apps/:appId" element={<AppDetailPage />} />
        <Route path="settings" element={<SettingsPage />} />
        <Route path="*" element={<Navigate to="/" replace />} />
      </Route>
    </Routes>
  );
}
