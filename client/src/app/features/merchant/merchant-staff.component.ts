import { StaffInvitationsComponent } from './staff-invitations.component';
import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { TranslatePipe } from '../../core/i18n/translate.pipe';
import { ApiService } from '../../core/services/api.service';

export const PERMISSION_LABELS: Record<string, string> = {
 'marketing.manage':'Manage campaign drafts and consented audiences',
  'costs.view':'View product costs','costs.manage':'Manage product costs','profitability.view':'View merchandise profitability',
  'catalog.view': 'View products and stock', 'catalog.manage': 'Manage products and stock',
  'orders.view': 'View orders and customer details', 'orders.manage': 'Update order statuses',
  'customers.manage':'Add internal customer notes', 'customers.view': 'View customer profiles', 'shipping.view': 'View shipping and collection journal', 'shipping.manage': 'Manage shipments and delivery failures',
  'finance.view': 'View COD collection and remittances', 'finance.manage': 'Record and reverse collection receipts',
  'returns.view': 'View returns', 'returns.manage': 'Manage returns and refunds',
  'reports.view': 'View sales reports', 'discounts.manage': 'Manage discounts', 'design.manage': 'Manage storefront and translations',
  'settings.view': 'View store configuration', 'settings.manage': 'Manage currencies, statuses and delivery areas',
  'notifications.manage': 'Manage email notifications', 'activity.view': 'View store activity'
};
interface StaffRole { id: string; name: string; version: number; permissions: string[]; memberCount: number; }
interface StaffMember { id: number; username: string; email: string; isActive: boolean; roleId: string; revision: string; }
interface StaffData { permissionCatalog: string[]; roles: StaffRole[]; members: StaffMember[]; owners: { id: number; username: string; isActive: boolean }[]; }
@Component({ standalone: true, imports: [StaffInvitationsComponent,CommonModule, FormsModule, TranslatePipe], templateUrl: './merchant-staff.component.html', styleUrl: './merchant-staff.component.css' })
export class MerchantStaffComponent {
  data: StaffData | null = null; loading = false; busy = false; error = ''; notice = '';
  labels = PERMISSION_LABELS;
  role = { id: '', name: '', version: 0, permissions: [] as string[] };
  member = { id: 0, username: '', email: '', password: '', roleId: '', revision: '', isActive: true, newPassword: '' };
  constructor(private api: ApiService) { this.load(); }
  load(): void {
    this.loading = true; this.error = ''; this.data = null;
    this.api.get<StaffData>('merchant/staff').subscribe({ next: data => { this.data = data; this.loading = false; }, error: e => { this.loading = false; this.error = e?.error?.message || 'Could not load employees and roles.'; } });
  }
  toggle(permission: string, checked: boolean): void { this.role.permissions = checked ? [...new Set([...this.role.permissions, permission])] : this.role.permissions.filter(p => p !== permission); }
  preset(kind: string): void {
    this.role.permissions = ({ catalog: ['catalog.view','catalog.manage'], orders: ['orders.view','orders.manage','shipping.view','shipping.manage'], support: ['orders.view','customers.view','returns.view'], analyst: ['reports.view'] } as Record<string,string[]>)[kind] || [];
  }
  editRole(role: StaffRole): void { this.role = { ...role, permissions: [...role.permissions] }; }
  resetRole(): void { this.role = { id: '', name: '', version: 0, permissions: [] }; }
  editMember(member: StaffMember): void { this.member = { ...member, password: '', newPassword: '' }; }
  resetMember(): void { this.member = { id: 0, username: '', email: '', password: '', roleId: '', revision: '', isActive: true, newPassword: '' }; }
  roleName(id: string): string { return this.data?.roles.find(role => role.id === id)?.name || '—'; }
  saveRole(): void { this.run(this.role.id ? this.api.put('merchant/staff/roles/' + this.role.id, this.role) : this.api.post('merchant/staff/roles', this.role), () => this.resetRole()); }
  deleteRole(role: StaffRole): void { if (role.memberCount) return; this.run(this.api.delete('merchant/staff/roles/' + role.id + '?version=' + role.version), () => this.resetRole()); }
  saveMember(): void {
    const body = this.member.id ? { roleId: this.member.roleId, revision: this.member.revision, isActive: this.member.isActive, newPassword: this.member.newPassword || null } :
      { username: this.member.username, email: this.member.email, password: this.member.password, roleId: this.member.roleId };
    this.run(this.member.id ? this.api.put('merchant/staff/members/' + this.member.id, body) : this.api.post('merchant/staff/members', body), () => this.resetMember());
  }
  private run(request: import('rxjs').Observable<unknown>, done: () => void): void {
    if (this.busy || this.loading) return; this.busy = true; this.error = ''; this.notice = '';
    request.subscribe({ next: () => { this.busy = false; done(); this.notice = 'Saved. Changed employee sessions must sign in again.'; this.load(); }, error: e => { this.busy = false; this.error = e?.error?.message || 'Could not save staff changes.'; } });
  }
}
