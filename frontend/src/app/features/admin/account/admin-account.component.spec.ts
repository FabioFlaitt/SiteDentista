import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { AdminAccountComponent } from './admin-account.component';

describe('AdminAccountComponent', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [AdminAccountComponent],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
  });

  it('clears the mismatch error when the new password is changed to match the confirmation', () => {
    const fixture = TestBed.createComponent(AdminAccountComponent);
    const { newPassword, confirmPassword } = fixture.componentInstance.form.controls;

    newPassword.setValue('Senha-Forte-123');
    confirmPassword.setValue('Senha-Forte-1234');
    expect(confirmPassword.hasError('mismatch')).toBeTrue();

    newPassword.setValue('Senha-Forte-1234');

    expect(confirmPassword.hasError('mismatch')).toBeFalse();
  });

  it('does not keep an old error message after an invalid submit', () => {
    const fixture = TestBed.createComponent(AdminAccountComponent);
    const component = fixture.componentInstance;
    const { currentPassword, newPassword, confirmPassword } = component.form.controls;

    newPassword.setValue('curta');
    component.submit();
    expect(component.errors().length).toBe(1);

    currentPassword.setValue('Atual-123456');
    newPassword.setValue('Senha-Forte-1234');
    confirmPassword.setValue('outra-coisa');
    component.submit();

    expect(component.errors()).toEqual([]);
  });
});
