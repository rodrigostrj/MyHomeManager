import { HttpErrorResponse } from '@angular/common/http';
import { describeError } from './problem';

describe('describeError', () => {
  it('uses the ProblemDetails detail the API sends', () => {
    const error = new HttpErrorResponse({
      status: 422,
      error: { title: 'Rule violated', detail: 'Nothing was bought.' },
    });

    expect(describeError(error)).toBe('Nothing was bought.');
  });

  it('falls back to the title, then the status', () => {
    expect(
      describeError(
        new HttpErrorResponse({ status: 403, error: { title: 'Only the owner can do this' } }),
      ),
    ).toBe('Only the owner can do this');
    expect(describeError(new HttpErrorResponse({ status: 500 }))).toBe(
      'Something went wrong (500).',
    );
  });

  it('says the user is offline when the request never left', () => {
    expect(describeError(new HttpErrorResponse({ status: 0 }))).toMatch(/offline/);
  });
});
