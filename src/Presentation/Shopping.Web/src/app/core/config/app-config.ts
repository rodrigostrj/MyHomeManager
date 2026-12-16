import { HttpClient } from '@angular/common/http';
import {
  InjectionToken,
  inject,
  isDevMode,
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

/**
 * Loads `/config.json` before the first route resolves. A missing file keeps the defaults.
 * In development, `/config.local.json` (git-ignored) is merged on top, so local client ids never
 * have to be written into the committed file.
 */
export function provideAppConfig(): EnvironmentProviders {
  return provideAppInitializer(async () => {
    const config = inject(APP_CONFIG);
    const http = inject(HttpClient);
    const load = async (file: string): Promise<Partial<AppConfig>> => {
      try {
        const loaded = await firstValueFrom(http.get<unknown>(file));
        return loaded !== null && typeof loaded === 'object' ? (loaded as Partial<AppConfig>) : {};
      } catch {
        return {};
      }
    };

    const files = isDevMode() ? ['config.json', 'config.local.json'] : ['config.json'];
    const layers = await Promise.all(files.map(load));
    config.set(layers.reduce<AppConfig>(mergeConfig, DEFAULT_CONFIG));
  });
}

export function mergeConfig(base: AppConfig, layer: Partial<AppConfig>): AppConfig {
  return {
    apiBaseUrl: layer.apiBaseUrl ?? base.apiBaseUrl,
    google: { ...base.google, ...layer.google },
    microsoft: { ...base.microsoft, ...layer.microsoft },
  };
}

/** For tests: a fixed configuration, no HTTP call. */
export function provideTestConfig(overrides: Partial<AppConfig> = {}): Provider {
  return { provide: APP_CONFIG, useValue: signal<AppConfig>({ ...DEFAULT_CONFIG, ...overrides }) };
}
