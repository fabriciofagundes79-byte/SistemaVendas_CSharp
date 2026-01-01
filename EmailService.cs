using System;
using System.Net;
using System.Net.Mail;
using System.IO;
using System.Windows;
using MessageBox = System.Windows.MessageBox;

namespace SistemaVendas
{
    public class EmailService
    {
        // Configurações padrão (poderiam ser carregadas de um arquivo de config)
        private string _smtpHost = "smtp.gmail.com";
        private int _smtpPort = 587;
        private string _smtpUser = "seu-email@gmail.com";
        private string _smtpPass = "sua-senha-app"; // Senha de aplicativo se usar Gmail
        private bool _useSsl = true;

        public bool EnviarRelatorio(string destinatario, string assunto, string corpo, string caminhoAnexo)
        {
            try
            {
                using (MailMessage mail = new MailMessage())
                {
                    mail.From = new MailAddress(_smtpUser, "Sistema de Vendas");
                    mail.To.Add(destinatario);
                    mail.Subject = assunto;
                    mail.Body = corpo;
                    mail.IsBodyHtml = true;

                    if (!string.IsNullOrEmpty(caminhoAnexo) && File.Exists(caminhoAnexo))
                    {
                        Attachment attachment = new Attachment(caminhoAnexo);
                        mail.Attachments.Add(attachment);
                    }

                    using (SmtpClient smtp = new SmtpClient(_smtpHost, _smtpPort))
                    {
                        smtp.Credentials = new NetworkCredential(_smtpUser, _smtpPass);
                        smtp.EnableSsl = _useSsl;
                        smtp.Send(mail);
                    }
                }
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erro ao enviar e-mail: {ex.Message}", "Erro de E-mail", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
        }
    }
}
