import { Component, Input } from '@angular/core';
import { CommonModule } from '@angular/common';
import { TranslatePipe } from '../../core/i18n/translate.pipe';

/** Public capabilities and onboarding steps, independent of pricing/API loading. */
@Component({
  selector: 'app-platform-overview',
  standalone: true,
  imports: [CommonModule, TranslatePipe],
  templateUrl: './platform-overview.component.html',
  styleUrl: './platform-overview.component.css'
})
export class PlatformOverviewComponent {
  @Input() features: ReadonlyArray<{icon: string; title: string; description: string}> = [];
}
