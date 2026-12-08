using Genus.IoT.Essentials.Logging;

namespace Genus.IoT.DataPersistence
{
    public interface IErrorRepository
    {
        void Add(Error error);
    }
}
