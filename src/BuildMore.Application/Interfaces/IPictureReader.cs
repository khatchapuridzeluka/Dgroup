using BuildMore.Application.Models;

namespace BuildMore.Application.Interfaces;

/// <summary>Reads an uploaded PNG, JPEG or WebP picture and makes the smaller copy of it.</summary>
public interface IPictureReader
{
    /// <summary>Null when the file is not a picture it can read.</summary>
    PlanPicture? Read(byte[] file, int previewSize);
}
