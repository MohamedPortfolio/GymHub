
using GymHub.Models;
using GymHub.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;
using System.Security.Claims;

namespace GymHub.Areas.GymAdmin.Controllers;

[Area("GymAdmin")]
[Authorize(Roles = "GymAdmin")]
public class ProductController : Controller
{
    private readonly IRepository<Product> _productRepo;
    private readonly IRepository<Category> _categoryRepo;
    private readonly IRepository<Brand> _brandRepo;
    private readonly IRepository<Gym> _gymRepo;
    private readonly IWebHostEnvironment _environment;

    public ProductController(
        IRepository<Product> productRepo,
        IRepository<Category> categoryRepo,
        IRepository<Brand> brandRepo,
        IRepository<Gym> gymRepo,
        IWebHostEnvironment environment)
    {
        _productRepo = productRepo;
        _categoryRepo = categoryRepo;
        _brandRepo = brandRepo;
        _gymRepo = gymRepo;
        _environment = environment;
    }

    // GET: Index
    public async Task<IActionResult> Index()
    {
        var gym = await GetCurrentGymAsync(); //تحديد الجيم الخاص بالمستخدم الحالي

        if (gym == null)
            return Forbid();  //ممنوع الوصول إذا لم يكن هناك جيم مرتبط بالمستخدم الحالي

        var products = await _productRepo.GetListAsync(
            filter: p => p.GymId == gym.Id,
            includes: new Expression<Func<Product, object>>[]
            {
                p => p.Category,
                p => p.Brand
            },
            isTracked: false
        );

        return View(products);
    }

    // GET: Details
    public async Task<IActionResult> Details(int id)
    {
        var gym = await GetCurrentGymAsync();

        if (gym == null)
            return Forbid();

        var product = await _productRepo.GetOneAsync(
            filter: p => p.Id == id && p.GymId == gym.Id,
            includes: new Expression<Func<Product, object>>[]
            {
                p => p.Category,
                p => p.Brand
            },
            isTracked: false
        );

        if (product == null)
            return NotFound();

        return View(product);
    }

    // GET: Create
    public async Task<IActionResult> Create()
    {
        await LoadDropdownsAsync(); // وظيفتها تجهيز البيانات اللي هنستخدمها في القوائم دي

        return View();
    }

    // POST:    
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("Name,Description,Price,Stock,CategoryId,BrandId,Status")]
        Product product,
        IFormFile? mainImage)
    {
        var gym = await GetCurrentGymAsync(); 

        if (gym == null)
            return Forbid();

        product.GymId = gym.Id;

        if (!await _categoryRepo.AnyAsync(c => c.Id == product.CategoryId))
            ModelState.AddModelError("CategoryId", "Category is invalid.");

        if (!await _brandRepo.AnyAsync(b => b.Id == product.BrandId))
            ModelState.AddModelError("BrandId", "Brand is invalid.");

        if (mainImage != null && mainImage.Length > 0)
        {
            if (!IsValidImage(mainImage))
                ModelState.AddModelError("MainImage", "Invalid image file.");
        }

        if (!ModelState.IsValid)
        {
            await LoadDropdownsAsync();
            return View(product);
        }

        if (mainImage != null && mainImage.Length > 0)
        {
            product.MainImage = await SaveImageAsync(mainImage);
        }
        else
        {
            product.MainImage = "Default.png";
        }

        await _productRepo.AddAsync(product);
        await _productRepo.CommitAsync();

        TempData["Success"] = "Product created successfully.";

        return RedirectToAction(nameof(Index));
    }

    // GET: Edit
    public async Task<IActionResult> Edit(int id)
    {
        var gym = await GetCurrentGymAsync();

        if (gym == null)
            return Forbid();

        var product = await _productRepo.GetOneAsync(
            filter: p => p.Id == id && p.GymId == gym.Id
        );

        if (product == null)
            return NotFound();

        await LoadDropdownsAsync();

        return View(product);
    }

    // POST: Edit
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        [Bind("Id,Name,Description,Price,Stock,CategoryId,BrandId,Status")]
        Product product,
        IFormFile? mainImage)
    {
        if (id != product.Id)
            return BadRequest();

        var gym = await GetCurrentGymAsync();

        if (gym == null)
            return Forbid();

        var existingProduct = await _productRepo.GetOneAsync(
            filter: p => p.Id == id && p.GymId == gym.Id
        );

        if (existingProduct == null)
            return NotFound();

        if (!await _categoryRepo.AnyAsync(c => c.Id == product.CategoryId))
            ModelState.AddModelError("CategoryId", "Category is invalid.");

        if (!await _brandRepo.AnyAsync(b => b.Id == product.BrandId))
            ModelState.AddModelError("BrandId", "Brand is invalid.");

        if (mainImage != null && mainImage.Length > 0)
        {
            if (!IsValidImage(mainImage))
                ModelState.AddModelError("MainImage", "Invalid image file.");
        }

        if (!ModelState.IsValid)
        {
            product.MainImage = existingProduct.MainImage;
            await LoadDropdownsAsync();
            return View(product);
        }

        existingProduct.Name = product.Name;
        existingProduct.Description = product.Description;
        existingProduct.Price = product.Price;
        existingProduct.Stock = product.Stock;
        existingProduct.CategoryId = product.CategoryId;
        existingProduct.BrandId = product.BrandId;
        existingProduct.Status = product.Status;

        string? oldImage = existingProduct.MainImage;

        if (mainImage != null && mainImage.Length > 0)
        {
            existingProduct.MainImage = await SaveImageAsync(mainImage);
        }

        _productRepo.Update(existingProduct);
        await _productRepo.CommitAsync();

        if (mainImage != null && mainImage.Length > 0)
        {
            DeleteImage(oldImage);
        }

        TempData["Success"] = "Product updated successfully.";

        return RedirectToAction(nameof(Index));
    }

    // GET: Delete
    public async Task<IActionResult> Delete(int id)
    {
        var gym = await GetCurrentGymAsync();

        if (gym == null)
            return Forbid();

        var product = await _productRepo.GetOneAsync(
            filter: p => p.Id == id && p.GymId == gym.Id,
            includes: new Expression<Func<Product, object>>[]
            {
                p => p.Category,
                p => p.Brand
            },
            isTracked: false
        );

        if (product == null)
            return NotFound();

        return View(product);
    }

    // POST: Delete
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var gym = await GetCurrentGymAsync();

        if (gym == null)
            return Forbid();

        var product = await _productRepo.GetOneAsync(
            filter: p => p.Id == id && p.GymId == gym.Id
        );

        if (product == null)
            return NotFound();

        string? image = product.MainImage;

        _productRepo.Remove(product);

        try
        {
            await _productRepo.CommitAsync();
        }
        catch (DbUpdateException)
        {
            TempData["Error"] =
                "Cannot delete this product because it is related to other records.";

            return RedirectToAction(nameof(Index));
        }

        DeleteImage(image);

        TempData["Success"] = "Product deleted successfully.";

        return RedirectToAction(nameof(Index));
    }

    // Get the Gym belonging to the logged-in GymAdmin
    private async Task<Gym?> GetCurrentGymAsync()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(userId))
            return null;

        return await _gymRepo.GetOneAsync(
            filter: g => g.AdminUserId == userId,
            isTracked: false
        );
    }

    // Load Category and Brand dropdowns
    private async Task LoadDropdownsAsync()
    {
        var categories = await _categoryRepo.GetListAsync(
            filter: c => c.Status,
            isTracked: false
        );

        var brands = await _brandRepo.GetListAsync(
            filter: b => b.Status,
            isTracked: false
        );

        ViewBag.Categories = new SelectList(
            categories, "Id", "Title"
        );

        ViewBag.Brands = new SelectList(
            brands, "Id", "Name"
        );
    }

    // Validate uploaded image
    private bool IsValidImage(IFormFile file)
    {
        string[] allowedExtensions =
        {
            ".jpg", ".jpeg", ".png", ".webp"
        };

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();

        return allowedExtensions.Contains(extension)
               && file.Length <= 5 * 1024 * 1024;
    }

    // Save image
    private async Task<string> SaveImageAsync(IFormFile file)
    {
        string folder = Path.Combine(
            _environment.WebRootPath,
            "images",
            "products"
        );

        Directory.CreateDirectory(folder);

        string extension = Path.GetExtension(file.FileName);
        string fileName = $"{Guid.NewGuid()}{extension}";

        string filePath = Path.Combine(folder, fileName);

        using var stream = new FileStream(filePath, FileMode.Create);
        await file.CopyToAsync(stream);

        return fileName;
    }

    // Delete old image
    private void DeleteImage(string? imageName)
    {
        if (string.IsNullOrWhiteSpace(imageName) ||
            imageName == "Default.png")
            return;

        string folder = Path.Combine(
            _environment.WebRootPath,
            "images",
            "products"
        );

        string filePath = Path.Combine(folder, imageName);

        if (System.IO.File.Exists(filePath))
        {
            System.IO.File.Delete(filePath);
        }
    }
}
