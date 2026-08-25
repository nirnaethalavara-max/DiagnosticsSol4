using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Diagnostics.Infrastructure.Interfaces;
using Diagnostics.Shared.AuthDto;
using Diagnostics.Shared.Models;

namespace Diagnostics.Services
{
    public class PatientManagementService
    {
        private readonly IUnitOfWork _unitOfWork;

        public PatientManagementService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        // ЛОГІКА СТВАРЭННЯ ПАЦЫЕНТА
        public async Task CreatePatientAsync(CreatePatientWithTestsDto dto, long doctorId)
        {
            var existingRecords = await _unitOfWork.TestResults.GetByCardNumberAsync(dto.CardNumber);
            if (existingRecords != null && existingRecords.Any())
            {
                throw new InvalidOperationException($"Пацыент з нумарам карткі {dto.CardNumber} ужо існуе.");
            }

            if (dto.SelectedTests == null || !dto.SelectedTests.Any())
            {
                var emptyRecord = new TestResult
                {
                    CardNumber = dto.CardNumber,
                    PatientName = dto.PatientName,
                    SpeciesId = dto.SpeciesId,
                    Age = (long?)dto.Age,
                    Gender = dto.Gender,
                    Anamnesis = dto.Anamnesis,
                    TestId = 1,
                    ResultValue = 0,
                    TestDate = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                    DoctorId = doctorId
                };
                await _unitOfWork.TestResults.AddAsync(emptyRecord);
            }
            else
            {
                foreach (var testItem in dto.SelectedTests)
                {
                    var newResult = new TestResult
                    {
                        CardNumber = dto.CardNumber,
                        PatientName = dto.PatientName,
                        Age = (long?)dto.Age,
                        Gender = dto.Gender,
                        Anamnesis = dto.Anamnesis,
                        SpeciesId = dto.SpeciesId,
                        TestId = testItem.TestId,
                        ResultValue = testItem.ResultValue,
                        TestDate = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                        DoctorId = doctorId
                    };
                    await _unitOfWork.TestResults.AddAsync(newResult);
                }
            }

            await _unitOfWork.CompleteAsync();
        }

        public async Task UpdatePatientAsync(string cardNumber, PatientUpdateDto model)
        {
            // 1. Загружаем існуючыя запісы (яны нам патрэбны для праверкі і выдалення)
            var existingRecords = (await _unitOfWork.TestResults.GetByCardNumberAsync(cardNumber))?.ToList();

            if (existingRecords == null || !existingRecords.Any())
            {
                throw new InvalidOperationException("Пацыент з такой карткай не знойдзены для рэдагавання.");
            }

            // 2. ВЫПРАЎЛЕННЕ: Выдаляем УСЕ стары запісы тэстаў для гэтай карткі пацыента.
            // Гэта ачысціць базу перад запісам абноўленых дадзеных.
            _unitOfWork.TestResults.RemoveRange(existingRecords);

            // 3. Дадаем наўпрост новыя і абноўленыя тэсты, якія прыйшлі з кліента
            foreach (var test in model.SelectedTests)
            {
                var newRecord = new TestResult
                {
                    CardNumber = cardNumber,
                    PatientName = model.PatientName,
                    SpeciesId = model.SpeciesId,
                    Age = model.Age,
                    Gender = model.Gender,
                    Anamnesis = model.Anamnesis,
                    TestId = test.TestId,
                    ResultValue = test.ResultValue,
                    TestDate = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                };

                // Відавочна кажам EF дадаць запіс як новы
                await _unitOfWork.TestResults.AddAsync(newRecord);
            }

            // 4. Захоўваем усё адной транзакцыяй. EF выдаліць старое і дадасць новае.
            await _unitOfWork.CompleteAsync();
        }


    }
}
