import { Component, OnDestroy, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { HttpClientModule } from '@angular/common/http';
import { AssetService } from '../../services/asset.service';
import { SignalRService, ImportProgress } from '../../services/signalr.service';
import { Subscription } from 'rxjs';

@Component({
  selector: 'app-import',
  standalone: true,
  imports: [CommonModule, FormsModule, HttpClientModule],
  template: `
    <div class="container">
      <h2>Import Assets</h2>
      
      <div class="card mb-4">
        <div class="card-body">
          <h5 class="card-title">Upload CSV File</h5>
          <p class="card-text">Select a CSV file to import asset data.</p>
          
          <div class="mb-3">
            <input 
              type="file" 
              class="form-control" 
              accept=".csv" 
              (change)="onFileSelected($event)"
              [disabled]="isImporting">
          </div>
          
          <button 
            class="btn btn-primary" 
            (click)="importFile()" 
            [disabled]="!selectedFile || isImporting">
            Import File {{ selectedFile ? '(' + selectedFile.name + ')' : '' }}
          </button>
        </div>
      </div>
      
      <div *ngIf="progress" class="card">
        <div class="card-body">
          <h5 class="card-title">Import Progress</h5>
          
          <div class="mb-3">
            <label class="form-label">Status: <strong>{{ progress.stage }}</strong></label>
            <div class="progress">
              <div 
                class="progress-bar" 
                role="progressbar" 
                [style.width.%]="progress.percentComplete"
                [attr.aria-valuenow]="progress.percentComplete" 
                aria-valuemin="0" 
                aria-valuemax="100">
                {{ progress.percentComplete }}%
              </div>
            </div>
          </div>
          
          <div class="alert" [ngClass]="getAlertClass()">
            {{ progress.message }}
          </div>
        </div>
      </div>
    </div>
  `,
  styles: [`
    .container {
      max-width: 800px;
      margin: 0 auto;
      padding: 20px;
    }
    
    .progress {
      height: 25px;
    }
    
    .progress-bar {
      line-height: 25px;
      font-weight: bold;
    }
  `]
})
export class ImportComponent implements OnInit, OnDestroy {
  selectedFile: File | null = null;
  progress: ImportProgress | null = null;
  isImporting = false;
  
  private progressSubscription: Subscription | undefined;
  
  constructor(
    private assetService: AssetService,
    private signalRService: SignalRService
  ) {}
  
  ngOnInit(): void {
    // Start SignalR connection
    this.signalRService.startConnection()
      .then(() => {
        console.log('Connected to SignalR hub');
        
        // Subscribe to progress updates
        this.progressSubscription = this.signalRService.progress$.subscribe(
          progress => {
            this.progress = progress;
            
            // Update importing status based on progress stage
            this.isImporting = progress.stage !== 'Completed' && 
                              progress.stage !== 'Failed' &&
                              progress.stage !== 'NotStarted';
          }
        );
      })
      .catch(err => {
        console.error('Error connecting to SignalR hub:', err);
      });
  }
  
  ngOnDestroy(): void {
    // Unsubscribe from progress updates
    if (this.progressSubscription) {
      this.progressSubscription.unsubscribe();
    }
    
    // Stop SignalR connection
    this.signalRService.stopConnection()
      .then(() => console.log('Disconnected from SignalR hub'))
      .catch(err => console.error('Error disconnecting from SignalR hub:', err));
  }
  
  onFileSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    if (input.files && input.files.length > 0) {
      this.selectedFile = input.files[0];
      console.log('File selected:', this.selectedFile.name);
    } else {
      this.selectedFile = null;
      console.log('No file selected');
    }
  }
  
  importFile(): void {
    console.log('Import button clicked');
    
    if (!this.selectedFile) {
      console.error('No file selected');
      return;
    }
    
    console.log('Starting import for file:', this.selectedFile.name);
    this.isImporting = true;
    
    this.assetService.importAssets(this.selectedFile)
      .subscribe({
        next: (response) => {
          console.log('Import response:', response);
          // Progress updates will come through SignalR
        },
        error: (error) => {
          console.error('Import error full object:', error);
          this.isImporting = false;
          
          let errorMessage = this.extractErrorMessage(error);
          alert('Error importing file: ' + errorMessage);
        }
      });
  }
  
  private extractErrorMessage(error: any): string {
    // Log the error for debugging
    console.log('Error status:', error.status);
    console.log('Error message:', error.message);
    console.log('Error error:', error.error);
    
    // Handle different error types
    if (error.status === 0) {
      return 'Connection failed. Is the backend server running at https://localhost:7293?';
    }
    
    if (error.status === 400) {
      if (typeof error.error === 'string') {
        return error.error;
      }
      if (error.error?.message) {
        return error.error.message;
      }
      return 'Bad request. Check the file format.';
    }
    
    if (error.status === 413) {
      return 'File is too large. Maximum file size is 200 MB.';
    }
    
    if (error.status === 500) {
      return 'Server error. Check backend logs for details.';
    }
    
    // Try to extract string message
    if (typeof error.error === 'string') {
      return error.error;
    }
    
    if (error.message) {
      return error.message;
    }
    
    if (error.statusText) {
      return error.statusText;
    }
    
    return 'Unknown error occurred';
  }
  
  getAlertClass(): string {
    if (!this.progress) {
      return 'alert-info';
    }
    
    switch (this.progress.stage) {
      case 'Completed':
        return 'alert-success';
      case 'Failed':
        return 'alert-danger';
      case 'Started':
      case 'Validating':
      case 'Validated':
      case 'Importing':
        return 'alert-info';
      default:
        return 'alert-secondary';
    }
  }
}