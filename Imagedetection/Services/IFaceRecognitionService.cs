using Imagedetection.Models;

namespace Imagedetection.Services;

public interface IFaceRecognitionService
{
    Task<byte[]> GenerateFaceEncodingAsync(string imagePath, FaceRegion faceRegion);
    Task<Person?> RecognizeFaceAsync(byte[] faceEncoding);
    Task<double> CompareFacesAsync(byte[] encoding1, byte[] encoding2);
    Task<bool> IsSamePersonAsync(byte[] encoding1, byte[] encoding2, double threshold = 0.6);
    Task<double> GetBestSimilarityAsync(byte[] faceEncoding);
    Task<Person> CreateOrFindPersonAsync(string name, string? email = null);
    Task UpdatePersonAsync(int personId, string name, string? email = null);
    Task<List<PersonDto>> GetAllPeopleAsync();
    Task<PersonDto?> GetPersonByIdAsync(int personId);
} 