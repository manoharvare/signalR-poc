import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';

export interface Asset {
  asset_ID: string;
  asset_Type: string;
  location: string;
  installation_Date: Date;
  last_Maintenance_Date: Date;
  next_Maintenance_Due: Date;
  condition: string;
  operator: string;
  manufacturer: string;
  serial_Number: string;
  service_Cost_USD: number;
  status: string;
}

@Injectable({
  providedIn: 'root'
})
export class AssetService {
  private apiUrl = `${environment.apiBaseUrl}/asset`;

  constructor(private http: HttpClient) { }

  public getAssets(): Observable<Asset[]> {
    return this.http.get<Asset[]>(this.apiUrl);
  }

  public getAsset(id: string): Observable<Asset> {
    return this.http.get<Asset>(`${this.apiUrl}/${id}`);
  }

  public getAssetsByStatus(status: string): Observable<Asset[]> {
    return this.http.get<Asset[]>(`${this.apiUrl}/status/${status}`);
  }

  public getAssetsDueForMaintenance(): Observable<Asset[]> {
    return this.http.get<Asset[]>(`${this.apiUrl}/maintenance-due`);
  }

  public importAssets(file: File): Observable<string> {
    console.log('AssetService.importAssets called with file:', file.name);
    
    const formData = new FormData();
    formData.append('file', file);
    
    console.log('Sending request to:', `${this.apiUrl}/import-file`);
    
    return this.http.post(`${this.apiUrl}/import-file`, formData, {
      responseType: 'text'
    });
  }
}