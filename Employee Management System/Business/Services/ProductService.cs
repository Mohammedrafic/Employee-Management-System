using Employee_Management_System.Business.Interfaces;
using Employee_Management_System.DataAccess.Interfaces;
using Employee_Management_System.Models;

namespace Employee_Management_System.Business.Services;

public class ProductService(IProductRepository productRepository) : IProductService
{
    public Task<IReadOnlyList<Product>> GetAllProductsAsync(
        CancellationToken cancellationToken = default)
    {
        return productRepository.GetAllFromStoredProcedureAsync(cancellationToken);
    }

    public Task<Product?> GetProductByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        ValidateId(id);
        return productRepository.GetByIdAsync(id, cancellationToken);
    }

    public async Task<Product> CreateProductAsync(
        Product product,
        CancellationToken cancellationToken = default)
    {
        ValidateProduct(product);

        if (product.CreatedDate == default)
        {
            product.CreatedDate = DateTime.UtcNow;
        }

        return await productRepository.AddAsync(product, cancellationToken);
    }

    public async Task<Product?> UpdateProductAsync(
        int id,
        Product product,
        CancellationToken cancellationToken = default)
    {
        ValidateId(id);
        ValidateProduct(product);

        var existingProduct = await productRepository.GetByIdAsync(id, cancellationToken);

        if (existingProduct is null)
        {
            return null;
        }

        existingProduct.Name = product.Name;
        existingProduct.Description = product.Description;
        existingProduct.Price = product.Price;

        await productRepository.UpdateAsync(existingProduct, cancellationToken);
        return existingProduct;
    }

    public Task<bool> DeleteProductAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        ValidateId(id);
        return productRepository.DeleteAsync(id, cancellationToken);
    }

    private static void ValidateProduct(Product product)
    {
        ArgumentNullException.ThrowIfNull(product);

        if (string.IsNullOrWhiteSpace(product.Name))
        {
            throw new ArgumentException("Product name is required.", nameof(product));
        }

        if (product.Name.Length > 200)
        {
            throw new ArgumentException(
                "Product name cannot exceed 200 characters.",
                nameof(product));
        }

        if (product.Description?.Length > 2000)
        {
            throw new ArgumentException(
                "Product description cannot exceed 2000 characters.",
                nameof(product));
        }

        if (product.Price < 0)
        {
            throw new ArgumentException(
                "Product price cannot be negative.",
                nameof(product));
        }
    }

    private static void ValidateId(int id)
    {
        if (id <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(id), "Product ID must be greater than zero.");
        }
    }
}
