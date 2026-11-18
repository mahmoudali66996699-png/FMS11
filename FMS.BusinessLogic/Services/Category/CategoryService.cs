using FMS.BusinessLogic.DTOs.Category;
using FMS.Common;
using FMS.DataAccess.Models;
using FMS.DataAccess.Repositories.Category;
using Microsoft.EntityFrameworkCore;


namespace FMS.BusinessLogic.Services.Category
{
    public class CategoryService : ICategoryService
    {
        private readonly ICategoryRepository _repo;

        public CategoryService(ICategoryRepository repo)
        {
            _repo = repo;
        }


        public async Task<Result<RoomCategory>> GetByIdAsync(int id)
        {
            var category = await _repo.GetByIdAsync(id);

            if (category == null)
                return Result<RoomCategory>.Fail("Category not found.", ErrorType.NotFound);

            return Result<RoomCategory>.Ok(category);
        }

        public async Task<Result<RoomCategory>> CreateAsync(CreateCategoryDto dto)
        {
            if (!await _repo.FloorExistsAsync(dto.FloorId))
                return Result<RoomCategory>.Fail("Floor not found.", ErrorType.NotFound);

            if (await _repo.NameExistsAsync(dto.FloorId, dto.Name.Trim()))
                return Result<RoomCategory>.Fail("Category name already exists.");

            var category = new RoomCategory { FloorId = dto.FloorId, Name = dto.Name.Trim() };
            await _repo.AddAsync(category);
            await _repo.SaveChangesAsync();

            return Result<RoomCategory>.Ok(category, "Created successfully.");
        }



        public async Task<Result<RoomCategory>> UpdateAsync(int id, UpdateCategoryDto dto)
        {
            var category = await _repo.GetByIdAsync(id);

            if (category == null)
                return Result<RoomCategory>.Fail("Category not found.", ErrorType.NotFound);

            category.Name = dto.Name.Trim();
            _repo.Update(category);
            await _repo.SaveChangesAsync();
            return Result<RoomCategory>.Ok(category, "Updated successfully.");
        }


        public async Task<Result<RoomCategory>> DeleteAsync(int id)
        {
            var category = await _repo.GetByIdAsync(id);

            if (category == null)
                return Result<RoomCategory>.Fail("Category not found.", ErrorType.NotFound);

            bool hasRooms = await _repo.HasRoomsAsync(id);

            if (hasRooms)
                return Result<RoomCategory>.Fail("Cannot delete this category because it has rooms linked to it.", ErrorType.Conflict);

            _repo.Delete(category);
            await _repo.SaveChangesAsync();

            return Result<RoomCategory>.Ok(category, "Deleted successfully.");
        }





    }
}
