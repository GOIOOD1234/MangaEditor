
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using LiteDB;

public class DatabaseManager<T> : IDisposable
{
    private LiteDatabase db;
    private string collectionName;
    private const string DefaultFolder = "DatabasesManga";

    /// <summary>
    /// בונה את הנתיב המלא לקובץ המסד
    /// אם הנתיב הוא חלקי, מוסיף את תיקיית DatabasesManga
    /// </summary>
    private string GetFullPath(string dbName)
    {
        if (!dbName.EndsWith(".db", StringComparison.OrdinalIgnoreCase))
            dbName += ".db";

        if (!Path.IsPathRooted(dbName))
        {
            string folderPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, DefaultFolder);
            if (!Directory.Exists(folderPath))
                Directory.CreateDirectory(folderPath);

            dbName = Path.Combine(folderPath, dbName);
        }

        return dbName;
    }

    /// <summary>
    /// יוצר מסד נתונים חדש עם אוסף נתונים
    /// </summary>
    public void CreateDatabase(string dbName, string collectionName)
    {
        this.collectionName = collectionName;
        string fullPath = GetFullPath(dbName);

        db = new LiteDatabase(fullPath);

        var collection = db.GetCollection<T>(collectionName);
        collection.EnsureIndex("id");
    }

    /// <summary>
    /// פותח מסד נתונים קיים
    /// </summary>
    public void OpenDatabase(string dbName, string collectionName)
    {
        try
        {
            if (string.IsNullOrEmpty(dbName))
                return;

            this.collectionName = collectionName;
            string fullPath = GetFullPath(dbName);

            if (!File.Exists(fullPath))
            {
                MessageBox.Show($"Database file '{fullPath}' not found.");
                return;
            }

            db = new LiteDatabase(fullPath);
            var collection = db.GetCollection<T>(collectionName);
            collection.EnsureIndex("id");
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error opening database: {ex.Message}");
        }
    }

    /// <summary>
    /// מוסיף פריט לאוסף
    /// </summary>
    public void Insert(T item)
    {
        if (db == null)
            throw new InvalidOperationException("Database not opened.");

        var collection = db.GetCollection<T>(collectionName);
        collection.Insert(item);
        db.Checkpoint(); // שומר את השינויים מיידית
    }

    /// <summary>
    /// מחזיר את כל הפריטים באוסף
    /// </summary>
    public List<T> GetAll()
    {
        if (db == null)
            return new List<T>();

        var collection = db.GetCollection<T>(collectionName);
        return collection.FindAll().ToList();
    }

    /// <summary>
    /// מחזיר את האוסף עצמו
    /// </summary>
    public ILiteCollection<T> GetCollection()
    {
        if (db == null)
            throw new InvalidOperationException("Database not opened.");

        return db.GetCollection<T>(collectionName);
    }

    /// <summary>
    /// מוחק מסד נתונים
    /// </summary>
    public bool DeleteDatabase(string dbName)
    {
        try
        {
            string fullPath = GetFullPath(dbName);

            if (File.Exists(fullPath))
            {
                db?.Dispose();
                File.Delete(fullPath);
                return true;
            }
            else
            {
                MessageBox.Show($"Database file '{fullPath}' not found.");
                return false;
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error deleting database: {ex.Message}");
            return false;
        }
    }
    /// <summary>
    /// מוחק פריט מהאוסף לפי מזהה (id)
    /// </summary>
    public bool DeleteItem(string id)
    {
        if (db == null)
            throw new InvalidOperationException("Database not opened.");

        var collection = db.GetCollection<T>(collectionName);

        // מחיקה לפי שדה id
        return collection.DeleteMany(Query.EQ("id", id)) > 0;
    }

    public bool DeleteItemByObject(T item)
    {
        if (db == null)
            throw new InvalidOperationException("Database not opened.");

        var collection = db.GetCollection<T>(collectionName);

        // נניח שלכל אובייקט יש שדה id שמזהה אותו
        var idProperty = typeof(T).GetProperty("id");
        if (idProperty == null)
            throw new InvalidOperationException("The object has no 'id' property.");

        var idValue = idProperty.GetValue(item);
        if (idValue == null)
            throw new InvalidOperationException("The object has a null 'id'.");

        // מחיקה לפי ID שמצאנו מהאובייקט
        return collection.Delete(new LiteDB.BsonValue(idValue.ToString()));
    }

    public void Dispose()
    {
        db?.Dispose();
    }
}
