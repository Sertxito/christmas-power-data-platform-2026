import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ActivityApiService } from './activity-api.service';
import { API_BASE_URL } from './api.config';
import { AdaptActivityRequest, GenerateActivityRequest } from './activity.models';

describe('ActivityApiService', () => {
  let service: ActivityApiService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(ActivityApiService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('posts the generation request to /api/activities', () => {
    const request: GenerateActivityRequest = {
      topic: 'volcanes',
      age: 8,
      participants: 20,
      durationMinutes: 45,
    };

    service.generate(request).subscribe();

    const req = http.expectOne(`${API_BASE_URL}/api/activities`);
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual(request);
    req.flush({});
  });

  it('posts the adaptation request to /api/activities/{id}/adapt', () => {
    const request: AdaptActivityRequest = {
      targetAge: 14,
      scientificDepth: 'advanced',
      keepExperiment: true,
    };

    service.adapt('act-1', request).subscribe();

    const req = http.expectOne(`${API_BASE_URL}/api/activities/act-1/adapt`);
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual(request);
    req.flush({});
  });
});
