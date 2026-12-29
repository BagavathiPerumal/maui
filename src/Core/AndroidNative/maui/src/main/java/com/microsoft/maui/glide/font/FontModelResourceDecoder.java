package com.microsoft.maui.glide.font;

import android.graphics.Bitmap;
import android.graphics.Canvas;
import android.graphics.Paint;
import android.graphics.Rect;
import android.graphics.Typeface;

import androidx.annotation.NonNull;
import androidx.annotation.Nullable;

import com.bumptech.glide.load.Options;
import com.bumptech.glide.load.ResourceDecoder;
import com.bumptech.glide.load.engine.Resource;
import com.bumptech.glide.load.engine.bitmap_recycle.BitmapPool;
import com.bumptech.glide.load.engine.bitmap_recycle.BitmapPoolAdapter;
import com.bumptech.glide.load.resource.bitmap.BitmapResource;

import com.microsoft.maui.PlatformLogger;

public class FontModelResourceDecoder implements ResourceDecoder<FontModel, Bitmap> {
    private static final PlatformLogger logger = new PlatformLogger("FontModelResDecoder");

    private final BitmapPool bitmapPool;

    public FontModelResourceDecoder()
    {
        bitmapPool = new BitmapPoolAdapter();
    }

    @Override
    public boolean handles(@NonNull FontModel model, @NonNull Options options) {
        return true;
    }

    @Nullable
    @Override
    public Resource<Bitmap> decode(@NonNull FontModel model, int width, int height, @NonNull Options options) {
        Paint paint = new Paint();
        paint.setTextSize(model.getTextSize());
        paint.setAntiAlias(true);
        paint.setColor(model.getColor());
        paint.setTextAlign(Paint.Align.LEFT);

        Typeface tf = model.getTypeface();
        if (tf != null)
        {
            paint.setTypeface(tf);
        }

        String glyph = model.getGlyph();
        Rect bounds = new Rect();
        paint.getTextBounds(glyph, 0, glyph.length(), bounds);

        // Keep the font's intrinsic image size unless the visible glyph needs more room.
        int paintWidth = Math.max(Math.round(paint.measureText(glyph)), bounds.width());
        int paintHeight = Math.max(Math.round(-paint.ascent()) + Math.round(paint.descent()), bounds.height());

        Bitmap bmp = bitmapPool.get(Math.max(1, paintWidth), Math.max(1, paintHeight), Bitmap.Config.ARGB_8888);

        Canvas canvas = new Canvas(bmp);
        canvas.drawText(glyph, (paintWidth - bounds.width()) / 2 - bounds.left,
            (paintHeight - bounds.height()) / 2 - bounds.top, paint);

        if (logger.isVerboseLoggable) logger.v(model.toString());

        return new BitmapResource(bmp, bitmapPool);
    }
}
