using System;
using System.Collections;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif

namespace YugenMura
{
    public sealed partial class VillagePlayer
    {
        const string PhotoSuccess = "Foto berhasil disimpan";
        const string PhotoFailure = "Foto gagal disimpan. Silakan coba kembali.";
        bool photoSaving, photoFrameHidden;
        string photoStatus, photoLocation;
        float photoNoticeUntil;
        string previewPhotoFolder;

        bool RequestPhoto()
        {
            if (!photo || photoSaving || moving) return false;
            photoSaving = true;
            photoNoticeUntil = 0;
            StartCoroutine(CapturePhoto());
            return true;
        }

        IEnumerator CapturePhoto()
        {
            string location = null;
            Exception failure = null;
            try
            {
                // Let the saving notice paint before hiding IMGUI for the next complete frame.
                yield return new WaitForEndOfFrame();
                photoFrameHidden = true;
                yield return null;
                yield return new WaitForEndOfFrame();

                Task<byte[]> encoding = null;
                Texture2D frame = null;
                try
                {
                    frame = ScreenCapture.CaptureScreenshotAsTexture();
                    if (!HasVisiblePixels(frame)) throw new IOException("Empty or black render");
                    byte[] pixels = frame.GetRawTextureData();
                    var format = frame.graphicsFormat;
                    uint pixelWidth = (uint)frame.width, pixelHeight = (uint)frame.height;
                    encoding = Task.Run(() =>
                    {
                        byte[] png = ImageConversion.EncodeArrayToPNG(pixels, format, pixelWidth, pixelHeight);
                        if (png == null || png.Length < 33 || png[0] != 137 || png[1] != 80 || png[2] != 78 || png[3] != 71)
                            throw new IOException("Invalid PNG data");
                        return png;
                    });
                }
                catch (Exception error) { failure = error; }
                finally
                {
                    if (frame) Destroy(frame);
                    photoFrameHidden = false;
                }
                if (failure != null) yield break;

                while (!encoding.IsCompleted) yield return null;
                if (encoding.IsFaulted || encoding.IsCanceled)
                {
                    failure = encoding.Exception?.GetBaseException() ?? new IOException("Encoding was cancelled");
                    yield break;
                }

                string file = $"YugenMura_{DateTime.Now:yyyyMMdd_HHmmss_fff}_{Guid.NewGuid():N}.png";
                byte[] bytes = encoding.Result;
#if UNITY_ANDROID && !UNITY_EDITOR
                const string storage = "android.permission.WRITE_EXTERNAL_STORAGE";
                bool? granted = null;
                try
                {
                    using var version = new AndroidJavaClass("android.os.Build$VERSION");
                    if (version.GetStatic<int>("SDK_INT") >= 29 || Permission.HasUserAuthorizedPermission(storage))
                        granted = true;
                    else
                    {
                        var callbacks = new PermissionCallbacks();
                        callbacks.PermissionGranted += _ => granted = true;
                        callbacks.PermissionDenied += _ => granted = false;
                        callbacks.PermissionDeniedAndDontAskAgain += _ => granted = false;
                        Permission.RequestUserPermission(storage, callbacks);
                    }
                }
                catch (Exception error) { failure = error; }
                if (failure != null) yield break;
                float permissionDeadline = Time.realtimeSinceStartup + 120;
                while (!granted.HasValue && Time.realtimeSinceStartup < permissionDeadline) yield return null;
                if (granted != true)
                {
                    failure = new IOException("Legacy gallery permission was denied or timed out");
                    yield break;
                }

                AndroidJavaObject save = null;
                try
                {
                    var signedBytes = new sbyte[bytes.Length];
                    Buffer.BlockCopy(bytes, 0, signedBytes, 0, bytes.Length);
                    using var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                    using var activity = unity.GetStatic<AndroidJavaObject>("currentActivity");
                    using var gallery = new AndroidJavaClass("com.yugenmura.photo.GalleryWriter");
                    save = gallery.CallStatic<AndroidJavaObject>("save", activity, file, signedBytes);
                    if (save == null) throw new IOException("Gallery writer could not start");
                }
                catch (Exception error) { failure = error; }
                if (failure != null) yield break;

                using (save)
                {
                    for (;;)
                    {
                        bool done = false;
                        try
                        {
                            done = save.Call<bool>("isDone");
                            if (done)
                            {
                                location = save.Call<string>("location");
                                if (string.IsNullOrEmpty(location))
                                    failure = new IOException(save.Call<string>("failure") ?? "Gallery did not return an image");
                            }
                        }
                        catch (Exception error) { failure = error; }
                        if (done || failure != null) break;
                        yield return null;
                    }
                }
#else
                string folder = previewPhotoFolder ?? Application.persistentDataPath;
                var writing = Task.Run(() => WriteDesktopPhoto(folder, file, bytes));
                while (!writing.IsCompleted) yield return null;
                if (writing.IsFaulted || writing.IsCanceled)
                    failure = writing.Exception?.GetBaseException() ?? new IOException("Photo save was cancelled");
                else location = writing.Result;
#endif
            }
            finally
            {
                photoFrameHidden = false;
                photoSaving = false;
                UpdateCursor();
                bool saved = !string.IsNullOrEmpty(location) && failure == null;
                photoStatus = saved ? PhotoSuccess : PhotoFailure;
                photoLocation = saved ? (mobile ? "Galeri / Yugen Mura" : "Folder foto aplikasi") : null;
                photoNoticeUntil = Time.unscaledTime + 4;
                if (saved) Debug.Log("YUGEN PHOTO SAVED: " + location);
                else if (failure != null) Debug.LogWarning("YUGEN PHOTO ERROR: " + failure);
            }
        }

        static bool HasVisiblePixels(Texture2D frame)
        {
            if (!frame || frame.width < 2 || frame.height < 2) return false;
            for (int y = 1; y <= 5; y++)
                for (int x = 1; x <= 5; x++)
                {
                    Color sample = frame.GetPixel(frame.width * x / 6, frame.height * y / 6);
                    if (sample.maxColorComponent > 1f / 255f) return true;
                }
            return false;
        }

        static string WriteDesktopPhoto(string folder, string name, byte[] bytes)
        {
            Directory.CreateDirectory(folder);
            string path = Path.Combine(folder, name);
            string temporary = path + ".partial";
            try
            {
                using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write))
                    stream.Write(bytes, 0, bytes.Length);
                if (new FileInfo(temporary).Length != bytes.Length) throw new IOException("Incomplete PNG");
                File.Move(temporary, path);
                return path;
            }
            finally
            {
                if (File.Exists(temporary)) File.Delete(temporary);
            }
        }
    }
}
