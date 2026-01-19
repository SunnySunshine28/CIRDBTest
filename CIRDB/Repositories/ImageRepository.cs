using CIRDB.Entities;
using CIRDB.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CIRDB.Repositories;

public class ImageRepository
{
    public async Task<List<ImageEntity>> GetAllImagesAsync()
    {
        using var dbContext = new AppDbContext();
        return await dbContext.Images.ToListAsync();
    }

    public async Task AddImagesToDbAsync(List<ImageItem> images)
    {
        using var dbContext = new AppDbContext();


        await dbContext.Images.AddRangeAsync();
        await dbContext.SaveChangesAsync();
    }
}
