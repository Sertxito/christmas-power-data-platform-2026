import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_URL } from './api.config';
import {
  ActivityResponse,
  AdaptActivityRequest,
  GenerateActivityRequest,
} from './activity.models';

@Injectable({ providedIn: 'root' })
export class ActivityApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_BASE_URL}/api`;

  generate(request: GenerateActivityRequest): Observable<ActivityResponse> {
    return this.http.post<ActivityResponse>(`${this.baseUrl}/activities`, request);
  }

  adapt(activityId: string, request: AdaptActivityRequest): Observable<ActivityResponse> {
    return this.http.post<ActivityResponse>(
      `${this.baseUrl}/activities/${encodeURIComponent(activityId)}/adapt`,
      request,
    );
  }
}
