namespace Genus.IoT.Essentials.Web
{
    public class PostRequest<TEntity>
        where TEntity:class
    {
        public TEntity Entity { get; set; }
    }
}
