# List2D Grid Utility

`List2D` and `List2D<T>` (provided by the **Metriks** library dependency) represent structured
two-dimensional lists. These structures provide dynamic sizing capabilities and utility helpers to
manage cells, coordinates, and viewports on the TUI canvas grid.

---

## 1. Class Definition

```csharp
public class List2D<T> : List2D, IEnumerable<T>
```

---

## 2. Properties

* **`Count`**: Returns the total number of element cells (calculated as `XSize * YSize`).
* **`XSize`**: The horizontal column width.
* **`YSize`**: The vertical row height.
* **`this[int x, int y]`**: Gets or sets the element value at the specified column and row
  coordinate.

---

## 3. Dynamic Operations

Unlike standard multidimensional arrays (`T[,]`), `List2D` allows adding and removing rows/columns
at runtime:

### Adding Rows and Columns

- **`AddRow(List<T> row)`** / **`AddRow(T[] row)`**: Appends a new horizontal row of elements.
- **`AddCol(List<T> col)`** / **`AddCol(T[] col)`**: Appends a new vertical column of elements.

### Removing Rows and Columns

- **`RemoveRow(int index)`** / **`RemoveRow()`**: Removes a row at the specified index, or the last
  row if omitted.
- **`RemoveCol(int index)`** / **`RemoveCol()`**: Removes a column at the specified index, or the
  last column if omitted.

---

## 4. 2D Array Helpers (`NeoKolors.Extensions.Enumerable`)

In addition to `Metriks.List2D<T>`, `NeoKolors.Extensions.Enumerable` provides high-performance
extension methods directly on standard `T[,]` multidimensional arrays:

### Array Resizing

```csharp
using NeoKolors.Extensions;

// Resizes a 2D array while preserving existing content where possible
char[,] resized = myGridArray.Resize(newWidth, newHeight, fill: ' ');
```

### Array Filling

- **`Fill<T>(this T[,] array, T value)`**: Fills all cells in the grid with a specified value.
- **`FillCount<T>(this T[,] array, T value, int startX, int startY, int countX, int countY)`**:
  Fills a rectangular region by width/height counts.
- **`SafeFill<T>(this T[,] array, T value, int startX, int startY, int width, int height)`**: Safely
  fills a
  bounding region of cells, automatically clamping coordinates to fit within array bounds
  without throwing out-of-range exceptions.
- **`ToJagged<T>(this T[,] array)`**: Converts a 2D array into a jagged `T[][]` array.

---

## 5. Usage Example

```csharp
using Metriks;

// 1. Create a two-dimensional grid of integers
var grid = new List2D<int>();

// 2. Add elements
grid.AddRow(new[] { 1, 2, 3 });
grid.AddRow(new[] { 4, 5, 6 });

// 3. Access coordinates
int val = grid[1, 0]; // Returns 2

// 4. Convert directly to standard array
int[,] rawArray = grid.ToArray();
```
