import { Routes } from '@angular/router';
import { DashboardComponent } from './dashboard/dashboard.component';
import { ClaimsListComponent } from './claims-list/claims-list.component';
import { ClaimDetailComponent } from './claim-detail/claim-detail.component';

export const routes: Routes = [
  { path: 'dashboard', component: DashboardComponent },
  { path: 'claims', component: ClaimsListComponent },
  { path: 'claims/:claimId', component: ClaimDetailComponent },
  { path: '', pathMatch: 'full', redirectTo: 'dashboard' },
  { path: '**', redirectTo: 'dashboard' }
];
