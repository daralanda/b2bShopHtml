using B2bShop.Dal.Context;
using B2bShop.Dal.Entity;
using B2bShop.Infrastructure.ResponseDto;
using B2bShop.Plugin;

namespace B2bShop.Infrastructure.Service.FormService
{
    public interface IFormService
    {
        ResultDto<ContactMessage> MesajKaydet(ContactMessage m);
        ResultDto<DealerApplication> BasvuruKaydet(DealerApplication b);
    }

    /// <summary>İletişim / Bilgi Al formu ve bayilik başvurusu</summary>
    public class FormService(ShopDbContext db, B2bShop.Infrastructure.Service.BildirimService.IBildirimService bildirim,
                             B2bShop.Infrastructure.Service.KatalogService.IKatalogService katalog) : IFormService
    {
        public ResultDto<ContactMessage> MesajKaydet(ContactMessage m)
        {
            if (string.IsNullOrWhiteSpace(m.FullName) || string.IsNullOrWhiteSpace(m.Email) || string.IsNullOrWhiteSpace(m.Message))
                return new() { State = false, Message = "Ad soyad, e-posta ve mesaj zorunludur." };
            try
            {
                m.Id = 0; m.IsRead = false; m.CreatedDate = DateTime.Now;
                db.ContactMessages.Add(m);
                db.SaveChanges();
                bildirim.YeniMesaj(m, m.ProductId is int pid ? katalog.Urun(pid)?.Ad : null);   // yöneticilere mail (arka planda)
                return new() { State = true, Message = "Mesajınız alındı. En kısa sürede size dönüş yapacağız." };
            }
            catch (Exception ex)
            {
                HataKaydi.Yaz(ex);
                return new() { State = false, Message = "Mesaj kaydedilemedi, lütfen daha sonra tekrar deneyin." };
            }
        }

        public ResultDto<DealerApplication> BasvuruKaydet(DealerApplication b)
        {
            if (string.IsNullOrWhiteSpace(b.CompanyName) || string.IsNullOrWhiteSpace(b.ContactName) || string.IsNullOrWhiteSpace(b.Email) || string.IsNullOrWhiteSpace(b.Phone))
                return new() { State = false, Message = "Firma adı, yetkili, e-posta ve telefon zorunludur." };
            try
            {
                b.Id = 0; b.Status = 0; b.CreatedDate = DateTime.Now;
                db.DealerApplications.Add(b);
                db.SaveChanges();
                bildirim.YeniBasvuru(b);
                return new() { State = true, Message = "Başvurunuz alındı. Onaylandığında bilgilendirileceksiniz." };
            }
            catch (Exception ex)
            {
                HataKaydi.Yaz(ex);
                return new() { State = false, Message = "Başvuru kaydedilemedi, lütfen daha sonra tekrar deneyin." };
            }
        }
    }
}
