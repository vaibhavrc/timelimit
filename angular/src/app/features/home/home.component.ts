import { Component, inject } from '@angular/core';
import { AuthService } from '../../core/auth/auth.service';

@Component({
  selector: 'app-home',
  templateUrl: './home.component.html',
  styleUrl: './home.component.scss',
})
export class HomeComponent {
  private readonly authService = inject(AuthService);

  protected readonly user = this.authService.user;
  protected readonly rememberMe = this.authService.rememberMe;

  protected logout(): void {
    this.authService.logout().subscribe();
  }
}
