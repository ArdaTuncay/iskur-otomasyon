// Raporlar: "PDF olarak indir" tarayıcının yazdır penceresini açar; oradan "PDF olarak kaydet" seçilir.
// Yazdırırken yan menü ve düğmeler site.css'teki @media print kuralıyla gizlenir.
document.getElementById("printButton").addEventListener("click", function () {
    window.print();
});
