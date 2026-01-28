using System.IO;
using Mongo2Go;
using MongoDB.Driver;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Serializers;
using MongoDB.Bson.Serialization.Conventions;

namespace CodeTest.Infrastructure.Persistence
{
    public class PortfolioRepository : IPortfolioRepository
    {
        private readonly IMongoCollection<PortfolioData> _portfolioCollection;
        private static readonly MongoDbRunner _runner = MongoDbRunner.Start();

        static PortfolioRepository()
        {
            var pack = new ConventionPack { new CamelCaseElementNameConvention() };
            ConventionRegistry.Register("CamelCase", pack, t => true);

            if (!BsonClassMap.IsClassMapRegistered(typeof(PortfolioData)))
            {
                BsonClassMap.RegisterClassMap<PortfolioData>(cm =>
                {
                    cm.AutoMap();
                    cm.MapIdMember(c => c.Id).SetSerializer(new StringSerializer(BsonType.ObjectId));
                    cm.SetIgnoreExtraElements(true);
                });
            }

            // should work on every OS
            var importFile = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", "..", "..", "scripts", "portfolios.json");
            _runner.Import("portfolioServiceDb", "Portfolios", importFile, true);

            AppDomain.CurrentDomain.ProcessExit += (sender, args) => _runner.Dispose();
        }

        public PortfolioRepository()
        {
            var client = new MongoClient(_runner.ConnectionString);
            _portfolioCollection = client.GetDatabase("portfolioServiceDb").GetCollection<PortfolioData>("Portfolios");
        }

        public async Task<PortfolioData> GetPortfolio(string id)
        {
            if (!ObjectId.TryParse(id, out _))
            {
                return null;
            }

            var idFilter = Builders<PortfolioData>.Filter.Eq(portfolio => portfolio.Id, id) &
                           Builders<PortfolioData>.Filter.Ne(portfolio => portfolio.SoftDeleted, true);

            return await _portfolioCollection.Find(idFilter).FirstOrDefaultAsync();
        }

        public async Task DeletePortfolio(string id)
        {
            if (!ObjectId.TryParse(id, out _))
            {
                return;
            }

            var update = Builders<PortfolioData>.Update.Set(p => p.SoftDeleted, true);
            await _portfolioCollection.UpdateOneAsync(Builders<PortfolioData>.Filter.Eq(portfolio => portfolio.Id, id), update);
        }
    }
}