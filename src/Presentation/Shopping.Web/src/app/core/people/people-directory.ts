import { DOCUMENT } from '@angular/common';
import { Injectable, computed, effect, inject, signal } from '@angular/core';
import { AuthService } from '../auth/auth.service';
import { normalizeEmail, userIdFromEmail } from './user-id';

export interface Person {
  userId: string;
  email?: string;
  name?: string;
}

const STORAGE_KEY = 'mhm.people';

/**
 * The API identifies people only by user id. This directory remembers, on this device, the emails
 * the user has seen: their own, and the ones they typed to share a list. Anyone else shows as
 * "Member" until the API returns names (see the PR notes on the API gap).
 */
@Injectable({ providedIn: 'root' })
export class PeopleDirectory {
  private readonly storage = inject(DOCUMENT).defaultView?.localStorage;
  private readonly auth = inject(AuthService);
  private readonly known = signal<Record<string, Person>>(this.read());

  readonly me = computed(() => this.auth.user()?.userId ?? null);

  constructor() {
    effect(() => this.storage?.setItem(STORAGE_KEY, JSON.stringify(this.known())));
  }

  async remember(email: string, name?: string): Promise<Person> {
    const person: Person = {
      userId: await userIdFromEmail(email),
      email: normalizeEmail(email),
      name,
    };
    this.known.update((all) => ({ ...all, [person.userId]: { ...all[person.userId], ...person } }));
    return person;
  }

  isMe(userId: string): boolean {
    return userId === this.me();
  }

  find(userId: string): Person {
    const user = this.auth.user();
    if (user && user.userId === userId) return { userId, email: user.email, name: user.name };

    return this.known()[userId] ?? { userId };
  }

  /** First name: "Rodrigo" from "Rodrigo Souto", "Marie" from marie.souza@example.com, else "Member". */
  displayName(userId: string): string {
    const [first] = this.nameParts(userId);
    return first ? capitalize(first) : 'Member';
  }

  /** "RS" from "Rodrigo Souto" or rodrigo.souto@…, "R" from "Rodrigo", "?" when nothing is known. */
  initials(userId: string): string {
    const parts = this.nameParts(userId);
    if (parts.length === 0) return '?';

    const letters = parts.length > 1 ? parts[0][0] + parts[parts.length - 1][0] : parts[0][0];
    return letters.toUpperCase();
  }

  private nameParts(userId: string): string[] {
    const person = this.find(userId);
    const source = person.name?.trim() || person.email?.split('@')[0] || '';
    return source.split(/[\s._+-]+/).filter(Boolean);
  }

  private read(): Record<string, Person> {
    try {
      return JSON.parse(this.storage?.getItem(STORAGE_KEY) ?? '{}') as Record<string, Person>;
    } catch {
      return {};
    }
  }
}

function capitalize(value: string): string {
  return value.charAt(0).toUpperCase() + value.slice(1);
}
