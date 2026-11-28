import { fireEvent, render, screen, waitFor } from '@testing-library/react-native';
import { I18nextProvider } from 'react-i18next';
import { i18n } from '../../../lib/i18n';
import { SignInScreen } from '../components/SignInScreen';

const mockPush = jest.fn();
const mockReplace = jest.fn();

jest.mock('expo-router', () => ({
  useRouter: () => ({
    push: mockPush,
    replace: mockReplace,
  }),
}));

describe('SignInScreen', () => {
  beforeEach(() => {
    mockPush.mockClear();
    mockReplace.mockClear();
  });

  it('renders localized labels in pt-BR and validates form fields before submitting', async () => {
    await render(
      <I18nextProvider i18n={i18n}>
        <SignInScreen />
      </I18nextProvider>,
    );

    expect(screen.getByText('Entrar no Nōsu')).toBeTruthy();

    await fireEvent.changeText(screen.getByTestId('signin-email-input'), 'email-invalido');
    await fireEvent.changeText(screen.getByTestId('signin-password-input'), '123');
    await fireEvent.press(screen.getByTestId('signin-submit-button'));

    await waitFor(() => {
      expect(screen.getByText('Informe um endereço de e-mail válido.')).toBeTruthy();
      expect(screen.getByText('A senha deve ter pelo menos 8 caracteres.')).toBeTruthy();
    });

    expect(mockReplace).not.toHaveBeenCalled();
  });
});
