import { Routes } from '@angular/router';
import { ImportComponent } from './components/import/import.component';
import { AssetListComponent } from './components/asset-list/asset-list.component';

export const routes: Routes = [
  { path: '', redirectTo: 'assets', pathMatch: 'full' },
  { path: 'assets', component: AssetListComponent },
  { path: 'import', component: ImportComponent },
  { path: '**', redirectTo: 'assets' }
];
