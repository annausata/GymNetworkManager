using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace GymNetwork.Api.Data
{
    public class JsonRepository<T> : IRepository<T> where T : class
    {
        private readonly string _filePath;

        public JsonRepository(string fileName)
        {
            _filePath = Path.Combine(Directory.GetCurrentDirectory(), fileName);

            if (!File.Exists(_filePath))
            {
                File.WriteAllText(_filePath, "[]");
            }
        }

        public List<T> GetAll()
        {
            var json = File.ReadAllText(_filePath);
            return JsonSerializer.Deserialize<List<T>>(json) ?? new List<T>();
        }

        public void SaveAll(List<T> items)
        {
            var options = new JsonSerializerOptions { WriteIndented = true };
            var json = JsonSerializer.Serialize(items, options);
            File.WriteAllText(_filePath, json);
        }
    }
}