namespace Google_Like_Blazor.Services
{
    /// <summary>
    /// MongoDB GridFS file-storage service.
    /// </summary>
    /// <remarks>
    /// 🏷️ PLANNED — GridFS is registered in DI (<see cref="IGridSfRepo"/>) but the upload component
    /// (<c>UploadGenericFile.razor.cs</c>) currently saves files as byte arrays in the <c>files</c>
    /// MongoDB collection via <see cref="IFileRepo"/> instead. The GridFS code paths are commented out
    /// in the upload flow. To activate: uncomment the GridFS upload snippet in UploadGenericFile.
    /// GridFS support ships inside MongoDB.Driver 3.x (the separate GridFS package was retired).
    /// </remarks>
    public class GridSfService : IGridSfRepo
    {
        // One bucket per service instance instead of `new GridFSBucket(...)` per call.
        // MongoClient is the process-wide singleton registered in Program.cs.
        private readonly GridFSBucket _bucket;

        public GridSfService(MongoClient mongoClient, IOptions<ConnectionStringModel> dbSettings)
        {
            var mongoDatabase = mongoClient.GetDatabase(dbSettings.Value.DatabaseName);
            _bucket = new GridFSBucket(mongoDatabase);
        }

        /// <summary>Supprimer fichier</summary>
        public async Task DeleteFile(ObjectId id) =>
            await _bucket.DeleteAsync(id);

        public Task<byte[]> DownloadAsBytes(ObjectId id) =>
            _bucket.DownloadAsBytesAsync(id);

        public Task<byte[]> DownloadAsBytesByFileName(string fileName) =>
            _bucket.DownloadAsBytesByNameAsync(fileName);

        public async Task<GridFSFileInfo> FindFiles(string fileName)
        {
            var filter = Builders<GridFSFileInfo>.Filter.And(
                            Builders<GridFSFileInfo>.Filter.Where(x => x.Filename == fileName));
            var sort = Builders<GridFSFileInfo>.Sort.Descending(x => x.UploadDateTime);
            var options = new GridFSFindOptions
            {
                Limit = 1,
                Sort = sort
            };

            var cursor = await _bucket.FindAsync(filter, options);
            return (await cursor.ToListAsync()).FirstOrDefault()!;
            // fileInfo either has the matching file information or is null
        }

        public async Task<IList<GridFSFileInfo>> SearchFilesByKeyword(string fileName)
        {
            var filter = Builders<GridFSFileInfo>.Filter.And(
                            Builders<GridFSFileInfo>.Filter.Where(x =>
                            x.Filename.Contains(fileName) || x.Metadata.Contains(fileName)));
            var sort = Builders<GridFSFileInfo>.Sort.Descending(x => x.Filename);
            var options = new GridFSFindOptions
            {
                Limit = 100,
                Sort = sort
            };
            var cursor = await _bucket.FindAsync(filter, options);
            return await cursor.ToListAsync();
        }

        public async Task<ObjectId> UploadFile(string fileName, string fileExtention, byte[] file)
        {
            var options = new GridFSUploadOptions
            {
                ChunkSizeBytes = 524288, // 512 KB

                Metadata = new BsonDocument
                {
                    { "resolution", "1080P" },
                    { "fileName", fileName },
                    { "type", fileExtention },
                    { "copyrighted", true }
                }
            };
            return await _bucket.UploadFromBytesAsync(fileName, file, options);
        }
    }
}
