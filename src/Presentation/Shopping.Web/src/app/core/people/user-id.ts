/**
 * Mirrors `UserId.FromEmail` in Shopping.Domain: a user's id is the UUID v5 (RFC 4122) of their
 * normalized email in a fixed namespace. The API returns only these ids, so the app computes the
 * id of an email it knows (the signed-in user, people they shared with) to show names instead.
 */
export const EMAIL_NAMESPACE = '3f6b1c2e-8a4d-4f0b-9c7e-5d2a1b0e9f10';

export function normalizeEmail(email: string): string {
  return email.trim().toLowerCase();
}

export async function userIdFromEmail(email: string): Promise<string> {
  const normalized = normalizeEmail(email);
  if (!normalized.includes('@')) throw new Error('Not an email address.');

  return uuidV5(EMAIL_NAMESPACE, normalized);
}

export async function uuidV5(namespace: string, name: string): Promise<string> {
  const namespaceBytes = parseUuid(namespace);
  const nameBytes = new TextEncoder().encode(name);
  const data = new Uint8Array(namespaceBytes.length + nameBytes.length);
  data.set(namespaceBytes);
  data.set(nameBytes, namespaceBytes.length);

  const hash = new Uint8Array(await crypto.subtle.digest('SHA-1', data));
  const bytes = hash.slice(0, 16);
  bytes[6] = (bytes[6] & 0x0f) | 0x50; // version 5
  bytes[8] = (bytes[8] & 0x3f) | 0x80; // RFC 4122 variant

  return formatUuid(bytes);
}

function parseUuid(uuid: string): Uint8Array {
  const hex = uuid.replaceAll('-', '');
  return Uint8Array.from({ length: 16 }, (_, i) => parseInt(hex.slice(i * 2, i * 2 + 2), 16));
}

function formatUuid(bytes: Uint8Array): string {
  const hex = Array.from(bytes, (b) => b.toString(16).padStart(2, '0')).join('');
  return `${hex.slice(0, 8)}-${hex.slice(8, 12)}-${hex.slice(12, 16)}-${hex.slice(16, 20)}-${hex.slice(20)}`;
}
