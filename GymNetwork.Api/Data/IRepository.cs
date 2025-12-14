using System.Collections.Generic;

namespace GymNetwork.Api.Data
{
    public interface IRepository<T> where T : class
    {
        List<T> GetAll();
        void SaveAll(List<T> items);
    }
}