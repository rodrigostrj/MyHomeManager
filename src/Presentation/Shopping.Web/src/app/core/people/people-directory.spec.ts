import { TestBed } from '@angular/core/testing';
import { MARIE, RODRIGO, signInAs } from '../../../testing/fakes';
import { provideTestConfig } from '../config/app-config';
import { PeopleDirectory } from './people-directory';

describe('PeopleDirectory', () => {
  function setup() {
    TestBed.configureTestingModule({ providers: [provideTestConfig()] });
    return TestBed.inject(PeopleDirectory);
  }

  beforeEach(() => {
    localStorage.clear();
    signInAs();
  });

  it('names the signed-in user from their token', () => {
    const people = setup();

    expect(people.isMe(RODRIGO.userId)).toBe(true);
    expect(people.displayName(RODRIGO.userId)).toBe('Rodrigo');
    expect(people.initials(RODRIGO.userId)).toBe('RS');
  });

  it('shows "Member" for someone whose email this device has never seen', () => {
    const people = setup();

    expect(people.displayName(MARIE.userId)).toBe('Member');
    expect(people.initials(MARIE.userId)).toBe('?');
  });

  it('names people from the emails it remembers, and keeps them across visits', async () => {
    const people = setup();

    await people.remember('Marie.Souza@Example.com');
    TestBed.tick();

    const id = (await people.remember('marie.souza@example.com')).userId;
    expect(people.displayName(id)).toBe('Marie');
    expect(people.initials(id)).toBe('MS');
    expect(JSON.parse(localStorage.getItem('mhm.people')!)[id].email).toBe(
      'marie.souza@example.com',
    );
  });
});
