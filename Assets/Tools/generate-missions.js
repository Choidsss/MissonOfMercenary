const fs = require("fs");
const path = require("path");

const missionData = {
    missions : [
        {
            id: "first_combat",
            type: "kill",
            description: "테러리스트를 처치하라",
            targetCount: 7
        },
        {
            id: "robot_combat",
            type: "kill",
            description: "순찰로봇을 처치하라",
            targetCount: 6
        },
        {
            id: "second_combat",
            type: "kill",
            description: "테러리스트 잔당들을 소탕하라",
            targetCount: 15
        }
    ]
};

const outputPath = path.join(
    __dirname,
    "..",
    "Resources",
    "missions.json"
);

const json = JSON.stringify(missionData, null, 2);

fs.writeFileSync(outputPath, json, "utf8");