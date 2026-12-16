import { DEFAULT_CONFIG, mergeConfig } from './app-config';

describe('mergeConfig', () => {
  it('lets a later file set the client id without repeating the rest', () => {
    const committed = mergeConfig(DEFAULT_CONFIG, { apiBaseUrl: '/api', google: { clientId: '' } });
    const local = mergeConfig(committed, {
      google: { clientId: 'abc.apps.googleusercontent.com' },
    });

    expect(local).toEqual({
      apiBaseUrl: '/api',
      google: { clientId: 'abc.apps.googleusercontent.com' },
      microsoft: { clientId: '' },
    });
  });
});
