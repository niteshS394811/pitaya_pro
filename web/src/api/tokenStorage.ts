// Same job as the mobile app's TokenStorage: keeps the access/refresh token pair between visits.
const ACCESS_KEY = 'pitaya.accessToken';
const REFRESH_KEY = 'pitaya.refreshToken';

function read(key: string): string | null {
  try {
    return localStorage.getItem(key);
  } catch {
    return null;
  }
}

export const tokenStorage = {
  readAccessToken: () => read(ACCESS_KEY),
  readRefreshToken: () => read(REFRESH_KEY),
  save(accessToken: string, refreshToken: string) {
    try {
      localStorage.setItem(ACCESS_KEY, accessToken);
      localStorage.setItem(REFRESH_KEY, refreshToken);
    } catch {
      // Storage blocked (private mode): the session just won't survive a reload.
    }
  },
  clear() {
    try {
      localStorage.removeItem(ACCESS_KEY);
      localStorage.removeItem(REFRESH_KEY);
    } catch {
      // ignore
    }
  },
};
