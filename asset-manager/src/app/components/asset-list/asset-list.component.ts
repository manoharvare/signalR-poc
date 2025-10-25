import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { HttpClientModule } from '@angular/common/http';
import { AssetService, Asset } from '../../services/asset.service';

@Component({
  selector: 'app-asset-list',
  standalone: true,
  imports: [CommonModule, HttpClientModule],
  template: `
    <div class="container">
      <h2>Asset List</h2>
      
      <div class="mb-3">
        <button class="btn btn-sm btn-outline-primary me-2" (click)="loadAssets()">All Assets</button>
        <button class="btn btn-sm btn-outline-success me-2" (click)="loadAssetsByStatus('Active')">Active</button>
        <button class="btn btn-sm btn-outline-warning me-2" (click)="loadAssetsByStatus('Maintenance')">Maintenance</button>
        <button class="btn btn-sm btn-outline-danger me-2" (click)="loadAssetsByStatus('Retired')">Retired</button>
        <button class="btn btn-sm btn-outline-info" (click)="loadMaintenanceDue()">Maintenance Due</button>
      </div>
      
      <div *ngIf="loading" class="text-center my-4">
        <div class="spinner-border" role="status">
          <span class="visually-hidden">Loading...</span>
        </div>
      </div>
      
      <div *ngIf="error" class="alert alert-danger">
        {{ error }}
      </div>
      
      <div *ngIf="!loading && assets.length === 0" class="alert alert-info">
        No assets found. Import some assets first.
      </div>
      
      <div *ngIf="assets.length > 0" class="table-responsive">
        <table class="table table-striped table-hover">
          <thead>
            <tr>
              <th>Asset ID</th>
              <th>Type</th>
              <th>Location</th>
              <th>Condition</th>
              <th>Next Maintenance</th>
              <th>Status</th>
            </tr>
          </thead>
          <tbody>
            <tr *ngFor="let asset of assets">
              <td>{{ asset.asset_ID }}</td>
              <td>{{ asset.asset_Type }}</td>
              <td>{{ asset.location }}</td>
              <td>{{ asset.condition }}</td>
              <td>{{ asset.next_Maintenance_Due | date:'shortDate' }}</td>
              <td>
                <span class="badge" [ngClass]="getStatusBadgeClass(asset.status)">
                  {{ asset.status }}
                </span>
              </td>
            </tr>
          </tbody>
        </table>
      </div>
    </div>
  `,
  styles: [`
    .container {
      max-width: 1200px;
      margin: 0 auto;
      padding: 20px;
    }
    
    .badge {
      padding: 6px 10px;
    }
  `]
})
export class AssetListComponent implements OnInit {
  assets: Asset[] = [];
  loading = false;
  error: string | null = null;
  
  constructor(private assetService: AssetService) {}
  
  ngOnInit(): void {
    this.loadAssets();
  }
  
  loadAssets(): void {
    this.loading = true;
    this.error = null;
    
    this.assetService.getAssets().subscribe({
      next: (assets) => {
        this.assets = assets;
        this.loading = false;
      },
      error: (err) => {
        this.error = 'Error loading assets: ' + (err.message || 'Unknown error');
        this.loading = false;
      }
    });
  }
  
  loadAssetsByStatus(status: string): void {
    this.loading = true;
    this.error = null;
    
    this.assetService.getAssetsByStatus(status).subscribe({
      next: (assets) => {
        this.assets = assets;
        this.loading = false;
      },
      error: (err) => {
        this.error = `Error loading ${status} assets: ` + (err.message || 'Unknown error');
        this.loading = false;
      }
    });
  }
  
  loadMaintenanceDue(): void {
    this.loading = true;
    this.error = null;
    
    this.assetService.getAssetsDueForMaintenance().subscribe({
      next: (assets) => {
        this.assets = assets;
        this.loading = false;
      },
      error: (err) => {
        this.error = 'Error loading maintenance due assets: ' + (err.message || 'Unknown error');
        this.loading = false;
      }
    });
  }
  
  getStatusBadgeClass(status: string): string {
    switch (status.toLowerCase()) {
      case 'active':
        return 'bg-success';
      case 'maintenance':
        return 'bg-warning text-dark';
      case 'retired':
        return 'bg-danger';
      case 'pending':
        return 'bg-info text-dark';
      default:
        return 'bg-secondary';
    }
  }
}