using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable
namespace BhoomiIQ.Api.Migrations
{
    public partial class AdminUsers : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(name:"RegisteredAt",table:"AspNetUsers",type:"timestamp with time zone",nullable:true);
            migrationBuilder.AddColumn<DateTimeOffset>(name:"LastLoginAt",table:"AspNetUsers",type:"timestamp with time zone",nullable:true);
            migrationBuilder.AddColumn<bool>(name:"IsBlocked",table:"AspNetUsers",type:"boolean",nullable:false,defaultValue:false);
            migrationBuilder.CreateTable(name:"AdminAudits",columns:table=>new {
                Id=table.Column<Guid>(type:"uuid",nullable:false),
                ActorId=table.Column<string>(type:"character varying(450)",maxLength:450,nullable:false),
                TargetId=table.Column<string>(type:"character varying(450)",maxLength:450,nullable:false),
                Action=table.Column<string>(type:"character varying(40)",maxLength:40,nullable:false),
                At=table.Column<DateTimeOffset>(type:"timestamp with time zone",nullable:false)
            },constraints:table=>table.PrimaryKey("PK_AdminAudits",x=>x.Id));
            migrationBuilder.CreateIndex(name:"IX_AdminAudits_At",table:"AdminAudits",column:"At");
        }
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable("AdminAudits");
            migrationBuilder.DropColumn(name:"RegisteredAt",table:"AspNetUsers");
            migrationBuilder.DropColumn(name:"LastLoginAt",table:"AspNetUsers");
            migrationBuilder.DropColumn(name:"IsBlocked",table:"AspNetUsers");
        }
    }
}
