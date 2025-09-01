using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace _2VCT01_Program
{
    public static class CojtProcessor
    {
        public static async Task<string> ConvertFilesAsync(List<string> jtFiles, Action<string> onProgress = null)
        {
            if (jtFiles == null || jtFiles.Count == 0)
                return "Nenhum arquivo .jt selecionado.";

            var baseDir = Path.GetDirectoryName(jtFiles[0]);
            var outputDir = Path.Combine(baseDir, "JT_2_COJT");

            try
            {
                if (Directory.Exists(outputDir))
                    Directory.Delete(outputDir, true);

                Directory.CreateDirectory(outputDir);

                foreach (var jtPath in jtFiles)
                {
                    var fileName = Path.GetFileName(jtPath);
                    var baseName = Path.GetFileNameWithoutExtension(jtPath);
                    var cojtDir = Path.Combine(outputDir, baseName + ".cojt");

                    onProgress?.Invoke($"Convertendo: {fileName}...");

                    if (Directory.Exists(cojtDir))
                        Directory.Delete(cojtDir, true);

                    Directory.CreateDirectory(cojtDir);

                    var destPath = Path.Combine(cojtDir, fileName);
                    File.Copy(jtPath, destPath, true);

                    await Task.Delay(80);
                }

                onProgress?.Invoke("Conversão finalizada!");
                return $"Todos os arquivos foram convertidos.\nSaída: {outputDir}";
            }
            catch (Exception ex)
            {
                return $"Erro durante a conversão: {ex.Message}";
            }
        }
    }
}