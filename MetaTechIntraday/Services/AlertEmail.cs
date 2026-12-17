using System;
using System.Windows.Forms;
using System.Net.Mail;
using TradeStation.WebApi.Common.Options;

namespace MetaTechIntraday.Services
{
    public class AlertEmail
    {

        public void SendEmail(string Msg)
        {
            try
            {
                string Recipients = "REDACTED";
                string pw = $@"REDACTED";

                MailMessage mail = new MailMessage();
                mail.From = new MailAddress("REDACTED@example.com");
                mail.To.Add(Recipients);
                mail.Subject =  $@"{Environment.MachineName} Alert from Intraday Trading";
                mail.Body = Msg;

                SmtpClient smtpClient = new SmtpClient("smtp.sendgrid.net");
                smtpClient.Port = 587;
                smtpClient.Credentials = new System.Net.NetworkCredential("apikey", pw);
                smtpClient.EnableSsl = true;
                smtpClient.Timeout = 10000; /* in milliseconds */

                smtpClient.Send(mail);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.ToString());
            }
        }

    }
}
