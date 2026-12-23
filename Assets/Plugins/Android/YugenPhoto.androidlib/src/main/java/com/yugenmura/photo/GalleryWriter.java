package com.yugenmura.photo;

import android.content.ContentResolver;
import android.content.ContentValues;
import android.content.Context;
import android.media.MediaScannerConnection;
import android.net.Uri;
import android.os.Build;
import android.os.Environment;
import android.os.ParcelFileDescriptor;
import android.provider.MediaStore;
import android.util.Log;
import java.io.File;
import java.io.FileOutputStream;
import java.io.IOException;
import java.io.InputStream;
import java.io.OutputStream;
import java.util.concurrent.CountDownLatch;
import java.util.concurrent.TimeUnit;

public final class GalleryWriter {
    private static final String MIME_TYPE = "image/png";
    private static final String ALBUM = "Yugen Mura";

    private GalleryWriter() {}

    public static final class SaveResult {
        private volatile boolean done;
        private String location;
        private String failure;

        public boolean isDone() { return done; }
        public String location() { return location; }
        public String failure() { return failure; }
    }

    public static SaveResult save(Context context, String filename, byte[] png) {
        Context app = context.getApplicationContext();
        SaveResult result = new SaveResult();
        new Thread(() -> {
            try {
                if (png.length < 33) throw new IOException("PNG payload is empty");
                result.location = Build.VERSION.SDK_INT >= 29
                        ? saveMediaStore(app, filename, png)
                        : saveLegacy(app, filename, png);
            } catch (Exception error) {
                result.failure = error.toString();
                Log.w("YugenMuraPhoto", "Could not publish photo", error);
            } finally {
                result.done = true;
            }
        }, "YugenMuraPhoto").start();
        return result;
    }

    private static String saveMediaStore(Context context, String filename, byte[] png) throws IOException {
        ContentResolver resolver = context.getContentResolver();
        ContentValues values = new ContentValues();
        values.put(MediaStore.Images.Media.DISPLAY_NAME, filename);
        values.put(MediaStore.Images.Media.MIME_TYPE, MIME_TYPE);
        values.put(MediaStore.Images.Media.RELATIVE_PATH, Environment.DIRECTORY_PICTURES + "/" + ALBUM + "/");
        values.put(MediaStore.Images.Media.IS_PENDING, 1);
        Uri uri = resolver.insert(MediaStore.Images.Media.getContentUri(MediaStore.VOLUME_EXTERNAL_PRIMARY), values);
        if (uri == null) throw new IOException("MediaStore could not create a row");

        boolean published = false;
        try {
            try (OutputStream stream = resolver.openOutputStream(uri, "w")) {
                if (stream == null) throw new IOException("MediaStore output stream is unavailable");
                stream.write(png);
            }
            verifyLength(resolver, uri, png.length);
            ContentValues finished = new ContentValues();
            finished.put(MediaStore.Images.Media.IS_PENDING, 0);
            if (resolver.update(uri, finished, null, null) != 1) {
                throw new IOException("MediaStore could not publish the image");
            }
            published = true;
            return uri.toString();
        } finally {
            if (!published) removeRow(resolver, uri);
        }
    }

    private static void verifyLength(ContentResolver resolver, Uri uri, int expected) throws IOException {
        try (ParcelFileDescriptor file = resolver.openFileDescriptor(uri, "r")) {
            if (file == null) throw new IOException("Written photo cannot be opened");
            long size = file.getStatSize();
            if (size == expected) return;
            if (size >= 0) throw new IOException("Written photo size differs from PNG payload");
        }
        try (InputStream stream = resolver.openInputStream(uri)) {
            if (stream == null) throw new IOException("Written photo cannot be read");
            byte[] buffer = new byte[8192];
            long size = 0;
            for (int read; (read = stream.read(buffer)) != -1;) size += read;
            if (size != expected) throw new IOException("Incomplete image");
        }
    }

    @SuppressWarnings("deprecation")
    private static String saveLegacy(Context context, String filename, byte[] png) throws Exception {
        File album = new File(Environment.getExternalStoragePublicDirectory(Environment.DIRECTORY_PICTURES), ALBUM);
        if (!album.isDirectory() && !album.mkdirs()) throw new IOException("Could not create album");
        File file = new File(album, filename);
        if (!file.createNewFile()) throw new IOException("Photo already exists");
        CountDownLatch scanFinished = new CountDownLatch(1);
        Uri[] scanned = new Uri[1];
        boolean[] abandoned = new boolean[1];
        boolean published = false;
        try {
            try (FileOutputStream stream = new FileOutputStream(file)) {
                stream.write(png);
            }
            if (file.length() != png.length) throw new IOException("Incomplete image");
            MediaScannerConnection.scanFile(context, new String[]{file.getAbsolutePath()},
                    new String[]{MIME_TYPE}, (path, uri) -> {
                        synchronized (scanned) {
                            if (abandoned[0]) removeRow(context.getContentResolver(), uri);
                            else scanned[0] = uri;
                        }
                        scanFinished.countDown();
                    });
            if (!scanFinished.await(20, TimeUnit.SECONDS)) throw new IOException("Media scanner timed out");
            synchronized (scanned) {
                if (scanned[0] == null) throw new IOException("Media scanner returned no image");
                verifyLength(context.getContentResolver(), scanned[0], png.length);
                published = true;
                return scanned[0].toString();
            }
        } finally {
            if (!published) {
                synchronized (scanned) {
                    abandoned[0] = true;
                    removeRow(context.getContentResolver(), scanned[0]);
                }
                if (file.exists() && !file.delete()) Log.w("YugenMuraPhoto", "Could not remove incomplete file");
            }
        }
    }

    private static void removeRow(ContentResolver resolver, Uri uri) {
        if (uri == null) return;
        try { resolver.delete(uri, null, null); }
        catch (RuntimeException error) { Log.w("YugenMuraPhoto", "Could not remove incomplete media row", error); }
    }
}
