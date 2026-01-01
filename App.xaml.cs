using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

// Aliases para evitar ambiguidades com WinForms
using Application = System.Windows.Application;
using KeyEventArgs = System.Windows.Input.KeyEventArgs;
using KeyEventHandler = System.Windows.Input.KeyEventHandler;
using TextBox = System.Windows.Controls.TextBox;
using ComboBox = System.Windows.Controls.ComboBox;

namespace SistemaVendas
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            // Configura a cultura global para pt-BR para garantir formatação de moedas e números
            var culture = new System.Globalization.CultureInfo("pt-BR");
            System.Threading.Thread.CurrentThread.CurrentCulture = culture;
            System.Threading.Thread.CurrentThread.CurrentUICulture = culture;
            FrameworkElement.LanguageProperty.OverrideMetadata(typeof(FrameworkElement), new FrameworkPropertyMetadata(
                System.Windows.Markup.XmlLanguage.GetLanguage(culture.IetfLanguageTag)));

            base.OnStartup(e);

            // Adiciona manipulador global para a tecla Enter em TextBoxes
            EventManager.RegisterClassHandler(typeof(TextBox), UIElement.KeyDownEvent, new KeyEventHandler(TextBox_KeyDown));
            EventManager.RegisterClassHandler(typeof(PasswordBox), UIElement.KeyDownEvent, new KeyEventHandler(PasswordBox_KeyDown));
            EventManager.RegisterClassHandler(typeof(ComboBox), UIElement.KeyDownEvent, new KeyEventHandler(ComboBox_KeyDown));
        }

        private void TextBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                var textBox = sender as TextBox;
                if (textBox != null && !textBox.AcceptsReturn)
                {
                    e.Handled = true;
                    var request = new TraversalRequest(FocusNavigationDirection.Next);
                    textBox.MoveFocus(request);
                }
            }
        }

        private void PasswordBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                var passwordBox = sender as PasswordBox;
                if (passwordBox != null)
                {
                    e.Handled = true;
                    var request = new TraversalRequest(FocusNavigationDirection.Next);
                    passwordBox.MoveFocus(request);
                }
            }
        }

        private void ComboBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                var comboBox = sender as ComboBox;
                if (comboBox != null)
                {
                    e.Handled = true;
                    var request = new TraversalRequest(FocusNavigationDirection.Next);
                    comboBox.MoveFocus(request);
                }
            }
        }
    }
}
