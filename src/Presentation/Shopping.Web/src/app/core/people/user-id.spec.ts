import { MARIE, RODRIGO } from '../../../testing/fakes';
import { userIdFromEmail, uuidV5 } from './user-id';

describe('user id', () => {
  it('matches the RFC 4122 v5 test vector, like UuidV5 in Shopping.Domain', async () => {
    const dnsNamespace = '6ba7b810-9dad-11d1-80b4-00c04fd430c8';

    expect(await uuidV5(dnsNamespace, 'www.example.com')).toBe(
      '2ed6657d-e927-568b-95e1-2665a8aea6a2',
    );
  });

  it('derives the same id as the API for an email', async () => {
    expect(await userIdFromEmail(MARIE.email)).toBe(MARIE.userId);
    expect(await userIdFromEmail(RODRIGO.email)).toBe(RODRIGO.userId);
  });

  it('ignores letter case and surrounding spaces', async () => {
    expect(await userIdFromEmail('  Marie@Example.COM ')).toBe(MARIE.userId);
  });

  it('rejects text that is not an email', async () => {
    await expect(userIdFromEmail('marie')).rejects.toThrow('Not an email address.');
  });
});
