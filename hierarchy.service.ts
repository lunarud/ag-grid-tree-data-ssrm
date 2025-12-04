import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';

export interface HierarchyRow {
  id: string;
  parentId: string | null;
  ancestorIds: string[];
  title: string;
  level: number;
  hasChildren: boolean;
}

export interface FilterModel {
  field: string;
  filterType: string;
  type: string;
  filter: string;
}

export interface SortModel {
  colId: string;
  sort: string;
}

export interface ServerSideRequest {
  startRow: number;
  endRow: number;
  groupKeys: string[];
  filterModel: FilterModel[];
  sortModel: SortModel[];
}

export interface ServerSideResponse {
  rowData: HierarchyRow[];
  rowCount: number;
}

@Injectable({
  providedIn: 'root'
})
export class HierarchyService {
  private apiUrl = 'http://localhost:5000/api/hierarchy';

  constructor(private http: HttpClient) {}

  getRows(request: ServerSideRequest): Observable<ServerSideResponse> {
    return this.http.post<ServerSideResponse>(`${this.apiUrl}/rows`, request);
  }

  getFilteredRows(request: ServerSideRequest): Observable<ServerSideResponse> {
    return this.http.post<ServerSideResponse>(`${this.apiUrl}/rows/filtered`, request);
  }

  seedData(): Observable<any> {
    return this.http.post(`${this.apiUrl}/seed`, {});
  }
}
