import { Component } from '@angular/core';
import { HierarchyGridComponent } from './components/hierarchy-grid.component';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [HierarchyGridComponent],
  template: `
    <div class="app-container">
      <app-hierarchy-grid />
    </div>
  `,
  styles: [`
    .app-container {
      height: 100vh;
      width: 100%;
    }
  `]
})
export class AppComponent {
  title = 'Hierarchy Tree App';
}
