import { HttpClient } from '@angular/common/http';
import {
  InjectionToken,
  inject,
  provideAppInitializer,
  signal,
  type EnvironmentProviders,
  type Provider,
} from '@angular/core';
import { firstValueFrom } from 'rxjs';

/**
 * Runtime settings, read from `/config.json` when the app starts. One build can then be deployed to
 * any environment: only that file changes. Client IDs are public values, not secrets.
 */
export interface AppConfig {
  /** Base URL of the Shopping API, without a trailing slash. `/api` goes through the dev proxy. */
  apiBaseUrl: string;
  google: { clientId: string };
  microsoft: { clientId: string };
}

export const DEFAULT_CONFIG: AppConfig = {
  apiBaseUrl: '/api',
  google: { clientId: '' },
  microsoft: { clientId: '' },
};

/** Holds the loaded configuration. Read it through `injectConfig()`. */
export const APP_CONFIG = new InjectionToken('APP_CONFIG', {
  providedIn: 'root',
  factory: () => signal<AppConfig>(DEFAULT_CONFIG),
});

export const injectConfig = () => inject(APP_CONFIG).asReadonly();

/** Loads `/config.json` before the first route resolves. A missing file keeps the defaults. */
export function provideAppConfig(): EnvironmentProviders {
  return provideAppInitializer(async () => {
    const config = inject(APP_CONFIG);
    const http = inject(HttpClient);

    try {
      const loaded = await firstValueFrom(http.get<Partial<AppConfig>>('config.json'));
      config.set({ ...DEFAULT_CONFIG, ...loaded });
    } catch {
      console.warn('config.json could not be loaded; using defaults.');
    }
  });
}

/** For tests: a fixed configuration, no HTTP call. */
export function provideTestConfig(overrides: Partial<AppConfig> = {}): Provider {
  return { provide: APP_CONFIG, useValue: signal<AppConfig>({ ...DEFAULT_CONFIG, ...overrides }) };
}
