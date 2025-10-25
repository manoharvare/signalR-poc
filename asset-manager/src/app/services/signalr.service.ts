import { Injectable } from '@angular/core';
import * as signalR from '@microsoft/signalr';
import { BehaviorSubject, Observable } from 'rxjs';
import { environment } from '../../environments/environment';

export interface ImportProgress {
  stage: string;
  percentComplete: number;
  message: string;
}

@Injectable({
  providedIn: 'root'
})
export class SignalRService {
  private hubConnection: signalR.HubConnection | undefined;
  private progressSubject = new BehaviorSubject<ImportProgress>({
    stage: 'NotStarted',
    percentComplete: 0,
    message: 'Import not started'
  });

  public progress$ = this.progressSubject.asObservable();

  constructor() { }

  public startConnection(): Promise<void> {
    this.hubConnection = new signalR.HubConnectionBuilder()
      .withUrl(environment.signalRHubUrl)
      .withAutomaticReconnect()
      .configureLogging(signalR.LogLevel.Information)
      .build();

    this.registerHandlers();

    return this.hubConnection.start()
      .then(() => {
        console.log('SignalR connection established');
      })
      .catch(err => {
        console.error('Error establishing SignalR connection:', err);
        throw err;
      });
  }

  public stopConnection(): Promise<void> {
    if (this.hubConnection) {
      return this.hubConnection.stop();
    }
    return Promise.resolve();
  }

  private registerHandlers(): void {
    if (!this.hubConnection) return;

    this.hubConnection.on('ReceiveProgressUpdate', (stage: string, percentComplete: number, message: string) => {
      console.log(`Progress update: ${stage} - ${percentComplete}% - ${message}`);
      this.progressSubject.next({
        stage,
        percentComplete,
        message
      });
    });
  }

  public isConnected(): boolean {
    return this.hubConnection?.state === signalR.HubConnectionState.Connected;
  }
}