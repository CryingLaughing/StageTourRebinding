using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace TourKeys;

// Never truncate the working profile to update it. A failed save leaves both
// the previous file and the user's last known-good backup available.
internal sealed class ProfileFile<T> where T:class
{
    const int Limit=2097152;
    static readonly JsonSerializerOptions json=new(){DefaultIgnoreCondition=JsonIgnoreCondition.WhenWritingDefault};
    readonly string file;
    public ProfileFile(string path)=>file=path;
    internal string Encode(T data)=>JsonSerializer.Serialize(data,json);

    T Decode(string path,Action<T> validate)
    {
        using var source=File.OpenRead(path);
        if(source.Length>Limit)throw new InvalidDataException("Profile size limit exceeded.");
        var value=JsonSerializer.Deserialize<T>(source,json)??throw new InvalidDataException("Empty profile.");
        validate(value);
        return value;
    }

    internal T Load(Action<T> validate,Action<string> recovered)
    {
        if(!File.Exists(file)&&!File.Exists(file+".bak"))return null;
        try {return Decode(file,validate);}
        catch(Exception e)
        {
            if(!File.Exists(file+".bak"))throw;
            var saved=Decode(file+".bak",validate);
            if(File.Exists(file))File.Move(file,file+".damaged-"+Guid.NewGuid().ToString("N"));
            File.Copy(file+".bak",file);
            recovered(e.Message);
            return saved;
        }
    }

    internal void Save(T data,Action<T> validate,Action apply,Action rollback)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(file));
        string stage=file+"."+Guid.NewGuid().ToString("N")+".tmp";
        try
        {
            using(var stream=new FileStream(stage,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            {
                JsonSerializer.Serialize(stream,data,json);
                stream.Flush(true);
            }
            if(Encode(Decode(stage,validate))!=Encode(data))
                throw new IOException("Could not verify the saved controls.");
            apply();
            try
            {
                if(File.Exists(file))File.Replace(stage,file,file+".bak");
                else File.Move(stage,file);
            }
            catch
            {
                rollback();
                throw;
            }
        }
        finally {if(File.Exists(stage))File.Delete(stage);}
    }
}
