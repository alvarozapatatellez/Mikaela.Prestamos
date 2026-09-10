using Mikaela.Prestamos.UI.Shared.Models.DTOs;
using Mikaela.Prestamos.UI.Shared.Services;

#if ANDROID
using Android.Graphics;
using Android.Content;
using AndroidX.Core.Content;
using Java.IO;
using Microsoft.Maui.Storage;
#endif

namespace Mikaela.Prestamos.UI.Services
{
    /// <summary>
    /// Genera un ticket visual del recibo (imagen PNG o PDF) y lo comparte por la hoja nativa de
    /// Android (WhatsApp, correo, Bluetooth, etc.) usando el Intent de compartir del sistema.
    /// Solo disponible en la app MAUI/Android; en otras plataformas devuelve false.
    /// </summary>
    public class MauiCompartirArchivoService : ICompartirArchivoService
    {
        public Task<bool> CompartirImagenAsync(ReciboImpresionDto recibo)
        {
#if ANDROID
            try
            {
                using var bitmap = GeneradorTicketImagen.Generar(recibo);
                using var stream = new MemoryStream();
                bitmap.Compress(Bitmap.CompressFormat.Png, 100, stream);
                return CompartirArchivoAsync(TicketFile.Name(recibo, "png"), stream.ToArray(), "image/png", "Recibo de pago");
            }
            catch (Exception ex)
            {
                return Fracaso(ex);
            }
#else
            return Task.FromResult(false);
#endif
        }

        public Task<bool> CompartirPdfAsync(ReciboImpresionDto recibo)
        {
#if ANDROID
            try
            {
                using var bitmap = GeneradorTicketImagen.Generar(recibo);
                return CompartirArchivoAsync(TicketFile.Name(recibo, "pdf"), GeneradorTicketPdf.Generar(bitmap), "application/pdf", "Recibo de pago");
            }
            catch (Exception ex)
            {
                return Fracaso(ex);
            }
#else
            return Task.FromResult(false);
#endif
        }

        public Task<bool> CompartirTextoAsync(ReciboImpresionDto recibo)
        {
#if ANDROID
            try
            {
                var intent = new Intent(Intent.ActionSend);
                intent.SetType("text/plain");
                intent.PutExtra(Intent.ExtraSubject, recibo.Titulo);
                intent.PutExtra(Intent.ExtraText, GeneradorTexto.Generar(recibo));
                AbrirHojaCompartir(intent, "Compartir recibo");
                return Task.FromResult(true);
            }
            catch (Exception ex)
            {
                return Fracaso(ex);
            }
#else
            return Task.FromResult(false);
#endif
        }

        public Task<bool> VerificarOSolicitarPermisoAsync()
        {
#if ANDROID
            // Android 10+ (API >= 29): el ticket se guarda en la caché de la app y se comparte
            // por FileProvider, por lo que no requiere permiso de almacenamiento.
            if (Android.OS.Build.VERSION.SdkInt >= Android.OS.BuildVersionCodes.Q)
                return Task.FromResult(true);

            // API < 29: escritura externa legacy si la hoja de compartir lo requiere.
            return PermisosAndroid.SolicitarAsync(Android.Manifest.Permission.WriteExternalStorage, esBluetooth: false);
#else
            return Task.FromResult(true);
#endif
        }

#if ANDROID
        private static Task<bool> Fracaso(Exception ex)
        {
            System.Console.WriteLine($"[Compartir] Error: {ex}");
            return Task.FromResult(false);
        }

        private static Task<bool> CompartirArchivoAsync(string fileName, byte[] data, string contentType, string titulo)
        {
            var ruta = GuardarEnCache(fileName, data);
            var contexto = Android.App.Application.Context;
            var archivo = new Java.IO.File(ruta);

            var uri = AndroidX.Core.Content.FileProvider.GetUriForFile(contexto,
                $"{contexto.PackageName}.fileprovider", archivo);

            var intent = new Intent(Intent.ActionSend);
            intent.SetType(contentType);
            intent.AddFlags(ActivityFlags.GrantReadUriPermission);
            intent.PutExtra(Intent.ExtraStream, uri);
            intent.PutExtra(Intent.ExtraSubject, titulo);

            AbrirHojaCompartir(intent, titulo);
            return Task.FromResult(true);
        }

        private static void AbrirHojaCompartir(Intent intent, string titulo)
        {
            var contexto = Android.App.Application.Context;
            var chooser = Intent.CreateChooser(intent, titulo);
            if (contexto is Android.App.Activity actividad)
            {
                actividad.StartActivity(chooser);
            }
            else
            {
                chooser.AddFlags(ActivityFlags.NewTask);
                contexto.StartActivity(chooser);
            }
        }

        private static string GuardarEnCache(string fileName, byte[] data)
        {
            var dir = FileSystem.CacheDirectory;
            var ruta = System.IO.Path.Combine(dir, fileName);
            System.IO.File.WriteAllBytes(ruta, data);
            return ruta;
        }
#endif
    }
}
