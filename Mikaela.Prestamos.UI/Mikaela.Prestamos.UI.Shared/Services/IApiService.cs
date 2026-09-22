namespace Mikaela.Prestamos.UI.Shared.Services
{
    public interface IApiService
    {
        Task<T?> GetAsync<T>(string endpoint);
        Task<List<T>> GetListAsync<T>(string endpoint);
        Task<T?> PostAsync<T>(string endpoint, object data);
        Task<T?> PutAsync<T>(string endpoint, object data);
        Task<bool> DeleteAsync(string endpoint);

        /// <summary>
        /// Envía un archivo (multipart/form-data) a api/proxy/{endpoint} y devuelve el resultado tipado.
        /// </summary>
        Task<T?> UploadFileAsync<T>(string endpoint, byte[] archivo, string fileName, string fieldName = "archivo");

        /// <summary>
        /// Obtiene un binario (imagen/archivo) desde el API. null si la petición falla o no hay contenido.
        /// </summary>
        Task<byte[]?> GetBytesAsync(string endpoint);
    }
}