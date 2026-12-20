import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { ApiErrorDto } from '../../../core/auth/auth.models';
import { AuthService } from '../../../core/auth/auth.service';
import {
  evaluatePasswordRules,
  passwordsMatchValidator,
  strictPasswordValidator,
  usernameValidator,
} from '../../../core/auth/auth.validators';

@Component({
  selector: 'app-register',
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: './register.component.html',
  styleUrl: './register.component.scss',
})
export class RegisterComponent {
  private readonly fb = inject(FormBuilder);
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);

  protected readonly errorMessage = signal<string | null>(null);
  protected readonly showPassword = signal<boolean>(false);
  protected readonly isLoading = this.authService.isLoading;

  protected readonly form = this.fb.nonNullable.group(
    {
      userName: ['', [Validators.required, usernameValidator()]],
      email: ['', [Validators.required, Validators.email, Validators.maxLength(256)]],
      fullName: ['', [Validators.required, Validators.maxLength(200)]],
      password: ['', [Validators.required, strictPasswordValidator()]],
      confirmPassword: ['', [Validators.required]],
      rememberMe: [false],
    },
    { validators: passwordsMatchValidator('password', 'confirmPassword') }
  );

  private readonly passwordValue = toSignal(this.form.controls.password.valueChanges, {
    initialValue: '',
  });

  protected readonly passwordRules = computed(() => evaluatePasswordRules(this.passwordValue()));

  protected togglePassword(): void {
    this.showPassword.update((v) => !v);
  }

  protected onSubmit(): void {
    this.errorMessage.set(null);

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.authService.register(this.form.getRawValue()).subscribe({
      next: () => void this.router.navigate(['/']),
      error: (err: unknown) => {
        if (err instanceof HttpErrorResponse) {
          const apiError = err.error as ApiErrorDto | undefined;
          this.errorMessage.set(apiError?.message ?? 'Registration failed. Please check your details.');
        } else {
          this.errorMessage.set('An unexpected error occurred while registering.');
        }
      },
    });
  }
}
