using MH.Utils;
using MH.Utils.Imaging;
using MH.Utils.Imaging.Exif;
using MH.Utils.Imaging.Jpeg;
using MH.Utils.Imaging.Xmp;
using System;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace PictureManager.Common.Features.MediaItem.Image;

public sealed class ImageS(ImageR r) {
  private static readonly XName _nCompressionQuality = MediaItemS.NsPM + "CompressionQuality";

  public bool TryEncodeJpeg(ImageM img, int quality) {
    try {
      var filePath = img.FilePath;
      var metadata = new ImageMetadata(filePath, JpegMetadataLoad.Xmp);
      var sameQuality = metadata.Jpeg.Xmp.Doc?.GetInt(_nCompressionQuality) == quality;

      if (sameQuality && !img.IsOnlyInDb) return true;

      using var encoded = new MemoryStream();

      if (!sameQuality)
        ImagingU.EncodeJpegTo(encoded, filePath, quality);
      else
        encoded.Write(File.ReadAllBytes(filePath));

      encoded.Position = 0;
      metadata = new ImageMetadata(encoded, JpegMetadataLoad.All);

      if (!sameQuality) {
        MediaItemS.EnsureCustomXmpNamespacePrefix();
        metadata.Jpeg.Xmp.EnsureDoc().SetProperty(_nCompressionQuality, quality.ToString(), XmpValueStyle.Attribute);
      }

      _writeMetadata(img, metadata);

      var originalCreationTime = new FileInfo(filePath).CreationTime;

      encoded.Position = 0;
      if (!metadata.Write(encoded, filePath)) throw new(MediaItemS._loc.Get(MediaItemS._loc.ErrMetadataWriting));

      MediaItemS.TryRestoreCreationTime(filePath, originalCreationTime);

      img.IsOnlyInDb = false;
    }
    catch (Exception ex) {
      Log.Error(ex, $"{MediaItemS._loc.Get(MediaItemS._loc.ErrMetadataSavedJustInDB)} {img.FilePath}");
      img.IsOnlyInDb = true;
    }

    r.IsModified = true;
    return !img.IsOnlyInDb;
  }

  public bool TryWriteMetadata(ImageM img) {
    try {
      if (!_writeMetadata(img)) throw new(MediaItemS._loc.Get(MediaItemS._loc.ErrMetadataWriting));
      img.IsOnlyInDb = false;
    }
    catch (Exception ex) {
      Log.Error(ex, $"{MediaItemS._loc.Get(MediaItemS._loc.ErrMetadataSavedJustInDB)} {img.FilePath}");
      img.IsOnlyInDb = true;
    }

    r.IsModified = true;
    return !img.IsOnlyInDb;
  }

  private static bool _writeMetadata(ImageM img) {
    var filePath = img.FilePath;
    var metadata = new ImageMetadata(filePath, JpegMetadataLoad.All);

    _writeMetadata(img, metadata);

    if (!metadata.IsModified) return true;

    var originalCreationTime = new FileInfo(filePath).CreationTime;

    var success = metadata.Write(filePath);

    MediaItemS.TryRestoreCreationTime(filePath, originalCreationTime);
    MediaItemS.RaiseMetadataWritten(img);

    return success;
  }

  private static void _writeMetadata(ImageM img, ImageMetadata metadata) {
    MediaItemS.WritePeople(metadata.Jpeg.Xmp, img);
    metadata.Rating = img.Rating;
    metadata.Comment = img.Comment;
    metadata.Keywords = img.Keywords?.Select(k => k.FullName).ToArray();
    metadata.Orientation = img.Orientation.ToExifOrientation();
    MediaItemS.WriteGeoNameId(metadata.Jpeg.Xmp, img);
  }

  public static void ResizeJpeg(ImageM img, string dest, int px, bool withMetadata, bool withThumbnail, int quality) {
    var metadata = new ImageMetadata(img.FilePath, JpegMetadataLoad.Size);
    var dateTaken = _getDateTaken(img.FileName, metadata);

    ImagingU.GetScaledSizeToPx(px, metadata.Width, metadata.Height, out var width, out var height);

    using var encoded = new MemoryStream();
    ImagingU.EncodeJpegTo(encoded, img.FilePath, quality, withMetadata, withThumbnail, width, height);

    encoded.Position = 0;
    metadata = new ImageMetadata(encoded, JpegMetadataLoad.All);
    metadata.UpdateDimensions();
    MediaItemS.EnsureCustomXmpNamespacePrefix();
    metadata.Jpeg.Xmp.EnsureDoc().SetProperty(_nCompressionQuality, quality.ToString(), XmpValueStyle.Attribute);

    if (withMetadata)
      _writeMetadata(img, metadata);
    else {
      metadata.Jpeg.Exif.EnsurePadding = false;
      metadata.Orientation = img.Orientation.ToExifOrientation();
    }

    encoded.Position = 0;
    metadata.Write(encoded, dest);

    if (dateTaken != null) {
      try {
        new FileInfo(img.FilePath).LastWriteTime = dateTaken.Value;
      }
      catch (Exception ex) {
        Log.Error(ex, MediaItemS._loc.Get(MediaItemS._loc.ErrUpdateLastWriteTime));
      }
    }
  }

  private static DateTime? _getDateTaken(string fileName, ImageMetadata metadata) {
    var date = DateTime.MinValue;

    var match = Regex.Match(fileName, "[0-9]{8}_[0-9]{6}");
    if (match.Success)
      DateTime.TryParseExact(match.Value, "yyyyMMdd_HHmmss", CultureInfo.InvariantCulture, DateTimeStyles.None, out date);

    if (date != DateTime.MinValue) return date;

    return metadata.DateTimeOriginal;
  }
}