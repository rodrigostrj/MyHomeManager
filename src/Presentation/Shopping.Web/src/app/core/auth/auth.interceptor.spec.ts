import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { signInAs } from '../../../testing/fakes';
import { provideTestConfig } from '../config/app-config';
import { AuthService } from './auth.service';
import { authInterceptor } from './auth.interceptor';

describe('authInterceptor', () => {
  let http: HttpClient;
  let backend: HttpTestingController;

  beforeEach(() => {
    localStorage.clear();
    signInAs();
    TestBed.configureTestingModule({
      providers: [
        provideTestConfig({ apiBaseUrl: '/api' }),
        provideRouter([]),
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
      ],
    });
    http = TestBed.inject(HttpClient);
    backend = TestBed.inject(HttpTestingController);
  });

  afterEach(() => backend.verify());

  it('sends the ID token to the API', () => {
    void firstValueFrom(http.get('/api/me/lists'));

    const request = backend.expectOne('/api/me/lists');
    expect(request.request.headers.get('Authorization')).toBe(
      `Bearer ${TestBed.inject(AuthService).token()}`,
    );
    request.flush([]);
  });

  it('does not send the token anywhere else', () => {
    void firstValueFrom(http.get('config.json'));

    expect(backend.expectOne('config.json').request.headers.has('Authorization')).toBe(false);
  });

  it('signs out and goes to sign-in when the API answers 401', async () => {
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    const response = firstValueFrom(http.get('/api/me/lists'));

    backend.expectOne('/api/me/lists').flush(null, { status: 401, statusText: 'Unauthorized' });

    await expect(response).rejects.toMatchObject({ status: 401 });
    expect(TestBed.inject(AuthService).isSignedIn()).toBe(false);
    expect(navigate).toHaveBeenCalledWith(['/sign-in'], { queryParams: { returnUrl: '/' } });
  });
});
