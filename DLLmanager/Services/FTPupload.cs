using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.IO;
using System.Net;

namespace Optimization
{
    public static class FTPupload
    {
        /* code source https://docs.microsoft.com/en-us/dotnet/framework/network-programming/how-to-upload-files-with-ftp */
        public static string UploadStrikerOrders(string htmlLocalFileFullPath) 
        {
            string ftpResponse = "none";

            /* swap lines below for move from debug to live */
            //FtpWebRequest request1 = (FtpWebRequest)WebRequest.Create("ftp://ftp.marvista.com/Metatechtrading.com/trades.html");
            //FtpWebRequest request2 = (FtpWebRequest)WebRequest.Create("ftp://ftp.marvista.com/Metatechtrading.com/trades.html");
            FtpWebRequest request1 = (FtpWebRequest)WebRequest.Create("ftp://ftp.marvista.com/Metatechtrading.com/orders.html");
            FtpWebRequest request2 = (FtpWebRequest)WebRequest.Create("ftp://ftp.marvista.com/Metatechtrading.com/orders.html");

            /* Login */
            request1.Credentials = new NetworkCredential("REDACTED", "REDACTED");

            /* Delete old file */
            request1.Method = WebRequestMethods.Ftp.DeleteFile;
            try
            {
                FtpWebResponse deleteRresponse = (FtpWebResponse)request1.GetResponse();
            }
            catch (Exception)
            {
                /* ignore error; probably file was not there to delete */
            }

            /* Upload new file */
            request2.Credentials = new NetworkCredential("REDACTED", "REDACTED");
            request2.Method = WebRequestMethods.Ftp.UploadFile;
            byte[] fileContents;
            using (StreamReader sourceStream = new StreamReader(htmlLocalFileFullPath))
            {
                fileContents = Encoding.UTF8.GetBytes(sourceStream.ReadToEnd());
            }
            request2.ContentLength = fileContents.Length;
            
            using (Stream requestStream = request2.GetRequestStream())
            {
                requestStream.Write(fileContents, 0, fileContents.Length);
            }

            using (FtpWebResponse uploadResponse = (FtpWebResponse)request2.GetResponse())
            {
                //ftpResponse = "! DEBUG MODE ! " + $"Upload File Complete, status {uploadResponse.StatusDescription}";
                ftpResponse = $"Upload File Complete, status {uploadResponse.StatusDescription}";
            }

            return ftpResponse;
        }
    }
}
