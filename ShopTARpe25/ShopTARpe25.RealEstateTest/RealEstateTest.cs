using Azure.Core;
using Microsoft.EntityFrameworkCore;
using Microsoft.Identity.Client;
using ShopTARpe25.ApplicationServices.Services;
using ShopTARpe25.Core.Domain;
using ShopTARpe25.Core.Dto;
using ShopTARpe25.Core.ServiceInterface;
using ShopTARpe25.Data;
using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace ShopTARpe25.RealEstateTest
{
    public class RealEstateTest : TestBase
    {
        [Fact]
        public async Task ShouldNot_AddEmptyRealEstate_WhenReturnResult()
        {
            // Arrange
            RealEstateDto dto = new()
            {
                Area = 120.5,
                Address = "Test location",
                RoomNumber = 3,
                BuildingType = "house",
                CreatedAt = DateTime.UtcNow,
                ModifiedAt = DateTime.UtcNow,
            };

            //Act Siin tuleb kutsuda RealEstate Create meetod esile
            var result = await Svc<IRealEstateServices>().Create(dto);

            //Assert
            Assert.NotNull(result);
        }

        //teha test, kus otsib ankeeti id alusel, aga seda ei ole andmebaasis
        //tuli vaade, mis ei sobi rakenduse jaoks.
        [Fact]
        public async Task ShouldNot_GetByIdRealEstate_WhenReturnsEqual()
        {
            //Arrange
            Guid databaseGuid = Guid.Parse("d3661e93-4701-40a7-9770-ef18cd3a3253");
            Guid wrongGuid = Guid.NewGuid();

            //Act
            await Svc<IRealEstateServices>().DetailsAsync(databaseGuid);

            //Assert
            //vastupidist loogikat tuleb kasutada
            Assert.NotEqual(wrongGuid, databaseGuid);
        }

        [Fact]
        public async Task Should_GetByIdRealestate_WhenReturnsEqual()
        {
            //arrange
            //see guid on juba andmebaasis olemas ankeedi juures
            Guid databaseGuid = Guid.Parse("d3661e93-4701-40a7-9770-ef18cd3a3253");
            //kui vajutad nupule, siis see guid saadetakse andmebaasi, mida võrreldakse
            Guid guid = Guid.Parse("d3661e93-4701-40a7-9770-ef18cd3a3253");

            //act
            await Svc<IRealEstateServices>().DetailsAsync(guid);

            //assert
            Assert.Equal(databaseGuid, guid);
        }

        //kustutamise meetotit on vaja testida. Andmebaasis on ankeet, mida 
        //tahan ära kustutada
        [Fact]
        public async Task Should_DeleteByIdRealEstate_WhenDeleteRealEstate()
        {
            //arrange
            //vaja oleks mockida ankeeti e teha meetod, kus on nakeedi andmed
            RealEstateDto dto = MockRealEstateData();

            //act
            var addRealEstate = await Svc<IRealEstateServices>().Create(dto);
            var deleteRealEstate = await Svc<IRealEstateServices>().Delete((Guid)addRealEstate.Id);

            //assert
            //võrdlen Id-sid, kas kustutasin selle ära, mis oli andmebaasis
            Assert.Equal(addRealEstate.Id, deleteRealEstate.Id);
        }

        //mul on kaks ankeeti loodud ja ühe kustutan ära
        //assertis võrdlen, kas need kaks on ühesugused
        [Fact]
        public async Task ShouldNot_DeleteByIdRealEstate_WhenDidNotDeleteRealestate()
        {
            //arrange
            var dto = MockRealEstateData();

            //act 
            var realEstate1 = await Svc<IRealEstateServices>().Create(dto);
            var realEstate2 = await Svc<IRealEstateServices>().Create(dto);

            var result = await Svc<IRealEstateServices>().Delete((Guid)realEstate2.Id);

            //assert
            Assert.NotEqual(realEstate1.Id, result.Id);
        }

        //uuendab andmeid
        [Fact]
        public async Task Should_UpdateRealEstate_WhenUpdateData()
        {
            //arrange
            var guid = new Guid("d3661e93-4701-40a7-9770-ef18cd3a3253");

            RealEstateDto dto = MockRealEstateData();

            RealEstateDto domain = new();

            domain.Id = guid;
            domain.Area = 200.0;
            domain.Address = "Update Location";
            domain.RoomNumber = 5;
            domain.BuildingType = "Villa";
            domain.CreatedAt = DateTime.UtcNow;
            domain.ModifiedAt = DateTime.UtcNow;

            //act
            await Svc<IRealEstateServices>().Update(dto);

            //assert, 5tk teha
            Assert.Equal(domain.Id, guid);
            Assert.NotEqual(dto.Area, domain.Area);
            Assert.NotEqual(dto.RoomNumber, domain.RoomNumber);
            //Võrrelda RoomNumbrit ja kasutada DoesNotMatch
            //DoesNotMatch tahab string andmetüüpe
            Assert.DoesNotMatch(dto.RoomNumber.ToString(), domain.RoomNumber.ToString());
            Assert.DoesNotMatch(dto.Address, domain.Address);
        }

        [Fact]
        public async Task Should_UpdateRealEstate_WhenUpdateDataVersion2()
        {
            //tuleb kasutada MockRealEstateDataUpdate ja MockRealEstateData2
            RealEstateDto dto = MockRealEstateData2();
            RealEstateDto updateDto = MockRealEstateDataUpdate();

            var createRealEstate = await Svc<IRealEstateServices>().Create(dto);
            var result = await Svc<IRealEstateServices>().Update(updateDto);

            //assert
            Assert.DoesNotMatch(createRealEstate.Address, result.Address);
            Assert.NotEqual(createRealEstate.ModifiedAt, result.ModifiedAt);
        }

        //kasutame ankeeti, kus kõik andmed on NULL
        //tuleb kasutada Create ja Update ära
        [Fact]
        public async Task ShouldNot_UpdateRealEstate_WhenDidNotUpdateData()
        {
            //arrange
            //kasutate MockRealEstateData meetodit, kus on andmed
            //tuleb kasutada Create meetodit, et andmed luua
            RealEstateDto dto = MockRealEstateData();
            RealEstateDto nullDto = MockNullRealEstateData();

            //tuleb teha uus meetod nimega MockNullRealEstateData(),
            //kus on tühjad andmed e null või ""
            var createRealEstate = await Svc<IRealEstateServices>().Create(dto);
            var result = await Svc<IRealEstateServices>().Update(nullDto);

            //assert
            //toimub võrdlemine, et andmed ei ole võrdsed
            Assert.NotEqual(createRealEstate.Id, result.Id);
            Assert.NotEqual(createRealEstate.Address, result.Address);
        }

        [Fact]
        public async Task ShouldCreateData_CréateRealEstateWithNegativeArea_WhenAreaIsNegative()
        {
            //arrange
            RealEstateDto Negativedto = NegativeMockRealEstateData();

            //act
            var NegativeRealEstate = await Svc<IRealEstateServices>().Create(Negativedto);

            //assert
            //kontrollime, et kas loodud kinnisvara objekt
            //aksepteerib negatiivset pindata
            Assert.NotNull(NegativeRealEstate);

        }

        //test kontrollib, et kas RealEstate kustutamisel
        //kaob ankeet süsteemist
        //tuleb kasutada Assertis Equal ja null
        [Fact]
        public async Task Should_RemoveRealEstateFromDatabase_WhenDelete()
        {
            //arrange
            RealEstateDto dto = MockRealEstateData();

            //act
            var createRealEstate = await Svc<IRealEstateServices>().Create(dto);
            var deleteRealEstate = await Svc<IRealEstateServices>().Delete((Guid)createRealEstate.Id);

            var result = await Svc<IRealEstateServices>().DetailsAsync((Guid)createRealEstate.Id);

            //assert
            Assert.Null(result);
            Assert.Equal(createRealEstate.Id, deleteRealEstate.Id);
        }

        //test kontrollib, et RealEstate RoomNumber-i uuendamisel muutuks see DB-s ära
        [Fact]
        public async Task Should_UpdateRealEstateRoomNumberInDatabase_WhenUpdate()
        {
            //arrange
            RealEstateDto dto = MockRealEstateData();
            var createRealEstate = await Svc<IRealEstateServices>().Create(dto);

            //loo täiesti uus DTO uuendamiseks, kus tracking viga ei teki
            RealEstateDto domain = MockRealEstateDataUpdate();
            //uuendame ainult RoomNumber tüüpi

            //act
            domain.RoomNumber = 10;
            var result = await Svc<IRealEstateServices>().Update(domain);

            //assert
            //kuidas teha Assertis niimodi, et kas uuendas tubade arvu nr 10 peale
            Assert.Equal(10, result.RoomNumber);
        }

        //kontrollie, kas ModifiedAt, muutub peale uuendamist
        [Fact]
        public async Task Should_UpdateRealEstateModifiedAt_WhenUpdate()
        {
            //arrange
            RealEstateDto dto = MockRealEstateData();
            var createRealEstate = await Svc<IRealEstateServices>().Create(dto);

            //loo täiesti uus DTO uuendamiseks, kus tracking viga ei teki
            RealEstateDto domain = MockRealEstateDataUpdate();
            //uuendame ainult RoomNumber tüüpi

            //act
            domain.ModifiedAt = DateTime.Now;
            var result = await Svc<IRealEstateServices>().Update(domain);

            //assert
            Assert.NotEqual(dto.ModifiedAt, result.ModifiedAt);
        }

        //Tunni lõpus pidi iseseisvalt tegema testi, mis vastaks tingimustele:

        //Kasuta Assert.NotNull ja Assert.Null, et kontrollida, kas objekt leiti.
        //Kasuta Assert.Equal, et kontrollida oodatud väärtusi.
        //Kasuta Assert.NotEqual, et kontrollida, et väärtus muutus.
        //Kasuta Assert.ThrowsAsync, kui teenus peab vigase sisendi korral erindi viskama.
        //Kasuta Assert.InRange, kui väärtus peab jääma lubatud vahemikku.

        [Fact]
        public async Task Should_TestRealEstate_WhenCheckingAllConditions()
        {
            // Arrange
            RealEstateDto dto = MockRealEstateData();
            var invalidDto = MockRealEstateData();

            // Act
            var createRealEstate = await Svc<IRealEstateServices>().Create(dto);

            dto.RoomNumber = 10;
            var updateRealEstate = await Svc<IRealEstateServices>().Update(dto);


            await Svc<IRealEstateServices>().Delete((Guid)createRealEstate.Id);
            var deleteRealEstate = await Svc<IRealEstateServices>().DetailsAsync((Guid)createRealEstate.Id);

            invalidDto.Area = -1;

            

            // Assert
            Assert.NotNull(createRealEstate);
            Assert.Null(deleteRealEstate);
            Assert.NotEqual(createRealEstate.RoomNumber, updateRealEstate.RoomNumber);
            Assert.Equal(10, updateRealEstate.RoomNumber);
            Assert.InRange(createRealEstate.Area.Value, 1, 500);
            await Assert.ThrowsAsync<ArgumentException>(() => Svc<IRealEstateServices>().Create(invalidDto));

        }

        //teha test, kus kogu ankeeti on väärtused null ja lisada see andmebaasi

        [Fact]
        public async Task Should_AddToRealEstate_WhenValueNull()
        {

            //Arrange
            RealEstateDto dto = new()
            {
                Area = null,
                Address = null,
                RoomNumber = null,
                BuildingType = null,
                CreatedAt = null,
                ModifiedAt = null,
            };

            //Act
            var createRealEstate = await Svc<IRealEstateServices>().Create(dto);

            //Assert
            Assert.NotNull(createRealEstate);
        }

        //kus alguses tehakse create ja siis detailsAsync

        [Fact]
        public async Task Should_ReturnRealEstate_WhenCorrectDataDetailsAsync()
        {
            //Arrange
            RealEstateDto dto = MockRealEstateData();


            //Act
            var createRealEstate = await Svc<IRealEstateServices>().Create(dto);
            var result = await Svc<IRealEstateServices>().DetailsAsync((Guid)createRealEstate.Id);

            //Assert
            Assert.NotNull(result);
            Assert.Equal(createRealEstate.Id, result.Id);
            Assert.Equal(createRealEstate.Area, result.Area);
            Assert.Equal(createRealEstate.Address, result.Address);
        }



        [Fact]
        public async Task Should_AddValidRealEstate_WhenDataIsValid()
        {
            //Arrange
            RealEstateDto dto = MockRealEstateData();

            //Act
            var createRealEstate = await Svc<IRealEstateServices>().Create(dto);
            var result = await Svc<IRealEstateServices>().DetailsAsync((Guid)createRealEstate.Id);


            //Assert
            Assert.IsType<double>(result.Area);
            Assert.IsType<Guid>(result.Id);
            Assert.IsType<string>(result.Address);
            Assert.IsType<DateTime>(result.CreatedAt);
        }

        [Fact]
        public async Task Should_DeleteRelatedImages_WhendeleteRealEstate()
        {
            //Arrange
            //Üks Mockdata
            //ankeediga on vaja ühedada pildid
            var dto = MockRealEstateData();
            var created = await Svc<IRealEstateServices>().Create(dto);

            var db = Svc<ShopTARpe25Context>();
            db.FileToDatabases.Add(new FileToDatabase
            {
                Id = Guid.NewGuid(),
                RealEstateId = created.Id,
                ImageTitle = "kitchen.jpg",
                ImageData = new byte[] { 1, 2, 3, 4 }
            });
            db.FileToDatabases.Add(new FileToDatabase
            {
                Id = Guid.NewGuid(),
                RealEstateId = created.Id,
                ImageTitle = "kitchen.jpg",
                ImageData = new byte[] { 5, 6, 7, 8 }
            });
            await db.SaveChangesAsync();

            //Act
            await Svc<IRealEstateServices>().Delete((Guid)created.Id);

            //Assert
            var leftovers = db.FileToDatabases
                .Where(x => x.RealEstateId == created.Id)
                .ToList();

            Assert.Empty(leftovers);
        }

        //kasutada Theory, kaks inlinedatat: Tartu, 2 ; Tallinn, 4
        //Should_NotFindRealEstate_AfterDelete

        [Theory]
        [InlineData("Tallinn", 4)]
        [InlineData("Tartu", 2)]
        public async Task Should_NotFindRealEstate_AfterDelete(
            string aadress,
            int roomNumber)
        {
            //Arrange
            var created = await Svc<IRealEstateServices>().Create(
                new RealEstateDto
                {
                    Area = 75.0,
                    RoomNumber = roomNumber,
                    Address = aadress,
                    BuildingType = "House"
                });

            //Act
            await Svc<IRealEstateServices>().Delete((Guid)created.Id);

            var result = await Svc<IRealEstateServices>().DetailsAsync((Guid)created.Id);

            //Assert
            Assert.Null(result);
        }

        //Theory
        //Uuendamisel salvestatakse uued väärtused

        [Theory]
        [InlineData("Pärnu", 3, 90.0)]
        [InlineData("Viljandi", 5, 140.0)]
        public async Task Should_UpdateRealEstate_WithNewValues(
            string newAadress,
            int newRoomNumber,
            double newArea)
        {
            var created = await Svc<IRealEstateServices>().Create(
            new RealEstateDto
            {
                Area = 75.0,
                RoomNumber = 1,
                Address = "Tallinn",
                BuildingType = "House"
            });

            var updateDto = new RealEstateDto
            {
                Address = newAadress,
                RoomNumber = newRoomNumber,
                Area = newArea,
                BuildingType = "House",
                CreatedAt = created.CreatedAt
            };

            var update = await Svc<IRealEstateServices>().Update(updateDto);

            Assert.Equal(newAadress, update.Address);
            Assert.Equal(newRoomNumber, update.RoomNumber);
            Assert.Equal(newArea, update.Area);
        }

        //Kustutamisel tagastatakse kustutatud kinnisvara


        //-----------------------------------------------------
        //Milleks Theory testi on vaja?
        //Selleks, et mitut andmerida korraga testida
        //-----------------------------------------------------


        [Theory]
        [InlineData("Haapsalu", 2)]
        [InlineData("Rakvere", 4)]
        public async Task Should_ReturnDeletedRealEstate_WhenDeleteById(
            string address,
            int roomNumber)
        {

            //Arrange
            var created = await Svc<IRealEstateServices>().Create(
            new RealEstateDto
            {
                Area = 75.0,
                RoomNumber = roomNumber,
                Address = address,
                BuildingType = "House"
            });

            //Act
            var result = await Svc<IRealEstateServices>().Delete((Guid)created.Id);

            //Assert
            Assert.NotNull(result);
            Assert.Equal(address, result.Address);
            Assert.Equal(roomNumber, result.RoomNumber);
        }

        //see loob kinnisvara, leiab selle, uuendab välju, kontrollib muutunu väärtusi
        //ja kustutab objekti

        [Theory]
        [InlineData("Tallinn", "Pärnu", 2, 4, 65.5, 120.0)]
        [InlineData("Tartu", "Viljandi", 3, 5, 80.0, 145.5)]
        [InlineData("Rakvere", "Haapsalu", 1, 2, 45.5, 70.0)]
        public async Task Should_CreateFindUpdateDeleteRealEstate(
            string address,
            string address2,
            int roomNumber,
            int roomNumber2,
            int area,
            int area2
            )
        {
            //Arrange
            var dto = new RealEstateDto
            {
                Address = address,
                RoomNumber = roomNumber,
                Area = area,
                BuildingType = "House"
            };

            //Act
            var created = await Svc<IRealEstateServices>().Create(dto);
            var originalData = await Svc<IRealEstateServices>().DetailsAsync((Guid)created.Id);

            var updateDto = new RealEstateDto
            {
                Id = created.Id,
                Address = address2,
                RoomNumber = roomNumber2,
                Area = area2,
                BuildingType = "House",
                CreatedAt = dto.CreatedAt
            };
            var update = await Svc<IRealEstateServices>().Update(updateDto);
            var updatedData = await Svc<IRealEstateServices>().DetailsAsync((Guid)created.Id);

            var delete = await Svc<IRealEstateServices>().Delete((Guid)created.Id);
            var deleteData = await Svc<IRealEstateServices>().DetailsAsync((Guid)created.Id);

            //Assert

            //Loomine ja leidmine 6

            Assert.NotNull(created);
            Assert.Equal(created.Id, originalData.Id);
            Assert.Equal(area, originalData.Area);
            Assert.Equal(roomNumber, originalData.RoomNumber);
            Assert.Equal(address, originalData.Address);
            Assert.Equal("House", originalData.BuildingType);

            //Assert uuendamine 8
            Assert.NotNull(update);
            Assert.Equal(originalData.Id, updatedData.Id);

            Assert.NotEqual(address, updatedData.Address);
            Assert.Equal(address2, updatedData.Address);

            Assert.NotEqual(1, 20, updatedData.RoomNumber);
            Assert.Equal(roomNumber2, updatedData.RoomNumber);

            Assert.InRange(area, updatedData.RoomNumber);
            Assert.Equal(area2, updatedData.Area);

            //Assert uuesti lugemine, et vaadata andmete uuendamist 4
            Assert.NotNull(updatedData);
            Assert.Equal(address2, updatedData.Address);
            Assert.Equal(roomNumber2, updatedData.RoomNumber);
            Assert.Equal(area2, updatedData.Area);

            //Assert kustutamine 3
            Assert.NotNull(delete);
            Assert.Equal(created.Id, delete.Id);
            Assert.Null(deleteData);

        }

        private RealEstateDto MockRealEstateData()
        {
            return new RealEstateDto
            {
                Area = 88.65,
                Address = "TestAddress",
                RoomNumber = 1,
                BuildingType = "TestBuildingType",
                CreatedAt = DateTime.Now,
                ModifiedAt = DateTime.Now
            };
        }

        private RealEstateDto NegativeMockRealEstateData()
        {
            return new RealEstateDto
            {
                Area = -88.65,
                Address = "TestAddress",
                RoomNumber = 1,
                BuildingType = "TestBuildingType",
                CreatedAt = DateTime.Now,
                ModifiedAt = DateTime.Now
            };
        }

        private RealEstateDto MockRealEstateData2()
        {
            return new RealEstateDto
            {
                Area = 120.00,
                Address = "Sample Address",
                RoomNumber = 8,
                BuildingType = "House",
                CreatedAt = DateTime.Now,
                ModifiedAt = DateTime.Now
            };
        }

        private RealEstateDto MockRealEstateDataUpdate()
        {
            return new RealEstateDto
            {
                Area = 100.00,
                Address = "Woodland",
                RoomNumber = 2,
                BuildingType = "Hideout",
                CreatedAt = DateTime.Now,
                ModifiedAt = DateTime.Now
            };
        }

        private RealEstateDto MockNullRealEstateData()
        {
            return new RealEstateDto
            {
                Area = null,
                Address = null,
                RoomNumber = 0,
                BuildingType = null,
                CreatedAt = null,
                ModifiedAt = null
            };
        }
    }
}
